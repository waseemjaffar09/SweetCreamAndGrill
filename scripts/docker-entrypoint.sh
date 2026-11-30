#!/bin/bash
set +x
set -euo pipefail
fail() { printf '%s\n' "$1" >&2; exit 1; }
case ${SQL_TUNNEL_ENABLED:-false} in
	false) unset TS_AUTHKEY; exec dotnet SweetCreamAndGrill.API.dll "$@" ;;
	true) ;;
	*) fail 'SQL_TUNNEL_ENABLED must be true or false.' ;;
esac
[[ $# == 0 && ${ASPNETCORE_ENVIRONMENT:-} == Production ]] || fail 'Tunnel mode requires normal Production startup.'
for key in TS_AUTHKEY TS_HOSTNAME SQL_TAILSCALE_HOST SQL_TAILSCALE_PORT ConnectionStrings__DefaultConnection; do
	[[ ${!key:-} =~ [^[:space:]] ]] || fail "Missing runtime setting: $key"
done
[[ $SQL_TAILSCALE_HOST =~ ^100\.([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})$ ]] &&
	(( 10#${BASH_REMATCH[1]} >= 64 && 10#${BASH_REMATCH[1]} <= 127 && 10#${BASH_REMATCH[2]} < 256 && 10#${BASH_REMATCH[3]} < 256 )) || fail 'Expected a Tailscale IPv4 destination.'
[[ $SQL_TAILSCALE_PORT =~ ^[1-9][0-9]{0,4}$ ]] && (( SQL_TAILSCALE_PORT <= 65535 )) || fail 'Invalid SQL destination port.'
[[ ${PORT:-} =~ ^[1-9][0-9]{0,4}$ ]] && (( PORT <= 65535 && PORT != 1055 && PORT != 14330 )) || fail 'Invalid or conflicting public PORT.'
cert=/etc/secrets/sqlserver.pem
[[ -f $cert && -s $cert && -r $cert ]] && grep -q '^-----BEGIN CERTIFICATE-----' "$cert" &&
	! grep -q 'PRIVATE KEY-----' "$cert" || fail 'SQL Server public certificate is missing, unreadable, or not a public PEM.'
prior_umask=$(umask)
umask 077
export -n TS_AUTHKEY ConnectionStrings__DefaultConnection
runtime=$(mktemp -d /tmp/sweetcream-tunnel.XXXXXXXX)
app= proxy= daemon=
cleanup() {
	trap - EXIT; trap '' TERM INT
	if [[ -n $app ]]; then
		kill -TERM "$app" 2>/dev/null || :
		for ((i=0;i<80;i++)); do kill -0 "$app" 2>/dev/null || break; sleep .1; done
	fi
	for p in "$proxy" "$daemon"; do [[ -z $p ]] || kill -TERM "$p" 2>/dev/null || :; done
	for ((i=0;i<20;i++)); do
		if ! kill -0 ${proxy:+"$proxy"} ${daemon:+"$daemon"} 2>/dev/null; then break; fi
		sleep .1
	done
	for p in "$app" "$proxy" "$daemon"; do
		[[ -z $p ]] || { kill -KILL "$p" 2>/dev/null || :; wait "$p" 2>/dev/null || :; }
	done
	rm -rf -- "$runtime"
}
trap cleanup EXIT
trap 'exit 143' TERM
trap 'exit 130' INT
printf '%s' "$TS_AUTHKEY" > "$runtime/authkey"
unset TS_AUTHKEY
clean=(env -i "PATH=$PATH" "HOME=$runtime" "TMPDIR=$runtime" DOTNET_EnableDiagnostics=0)
socket=$runtime/tailscaled.sock
"${clean[@]}" tailscaled --tun=userspace-networking --socks5-server=127.0.0.1:1055 --state=mem: --statedir="$runtime" --socket="$socket" >/dev/null 2>&1 &
daemon=$!
for ((i=0;i<50;i++)); do
	kill -0 "$daemon" 2>/dev/null || fail 'Tailscale daemon exited during startup.'
	[[ ! -S $socket ]] || break
	sleep .1
done
[[ -S $socket ]] || fail 'Tailscale control socket timed out.'
cli=("${clean[@]}" tailscale --socket="$socket")
timeout -k 2 30 "${cli[@]}" up --timeout=25s --auth-key="file:$runtime/authkey" --hostname="$TS_HOSTNAME" --accept-dns=false --accept-routes=false >/dev/null 2>&1 || fail 'Tailscale authentication or startup failed.'
rm -f -- "$runtime/authkey"
timeout 5 "${cli[@]}" ip -4 >/dev/null 2>&1 || fail 'Tailscale did not obtain a network address.'
"${clean[@]}" dotnet /opt/sql-forwarder/SqlForwarder.dll "$SQL_TAILSCALE_HOST" "$SQL_TAILSCALE_PORT" "$runtime/ready" &
proxy=$!
for ((i=0;i<20;i++)); do
	kill -0 "$daemon" 2>/dev/null && kill -0 "$proxy" 2>/dev/null || fail 'A tunnel process exited before readiness.'
	# A local accept alone is not success: only a successful upstream SOCKS CONNECT sets ready.
	(exec 3<>/dev/tcp/127.0.0.1/14330) 2>/dev/null || :
	sleep 1
	[[ ! -f $runtime/ready ]] || break
done
[[ -f $runtime/ready ]] || fail 'SQL upstream TCP probe timed out; check the tailnet policy, Windows firewall and SQL listener.'
export ConnectionStrings__DefaultConnection
umask "$prior_umask"
dotnet SweetCreamAndGrill.API.dll &
app=$!
finished=''
kill -0 "$proxy" 2>/dev/null && kill -0 "$daemon" 2>/dev/null || fail 'A required tunnel process stopped.'
rc=0; wait -n -p finished "$app" "$proxy" "$daemon" || rc=$?
[[ ${finished:-} == "$app" ]] || fail 'A required tunnel process stopped; terminating the API.'
exit "$rc"
