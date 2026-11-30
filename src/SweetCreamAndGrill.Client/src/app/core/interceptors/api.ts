import { HttpClient,HttpContext,HttpErrorResponse,HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError,finalize,from,switchMap,throwError } from 'rxjs';
import { CONFIG } from '../config';
import { GuestCsrf } from '../services/guest-csrf';
import { AuthService,AuthState,SILENT,ANONYMOUS,MANUAL_CSRF } from '../services/auth';
import { LoadingStore,Notifications,normalize } from '../services/feedback';
export const apiInterceptor:HttpInterceptorFn=(req,next)=>{
  const base=inject(CONFIG).api;
  // Only application-generated, root-relative paths can carry an internal credential.
  if(!req.url.startsWith(base+'/') || /[\\%]|\/\.\.(?:\/|$)/.test(req.url.split('?')[0]))return next(req);
  const state=inject(AuthState),auth=inject(AuthService),http=inject(HttpClient),loading=inject(LoadingStore),notices=inject(Notifications);
  const silent=req.context.get(SILENT),anonymous=req.context.get(ANONYMOUS),token=anonymous?null:state.token(),owner=state.user()?.id;
  const r=req.clone({withCredentials:true,transferCache:false,setHeaders:{'X-Correlation-ID':crypto.randomUUID(),...(token?{Authorization:`Bearer ${token}`}:{})}});
  const read=['GET','HEAD','OPTIONS'].includes(r.method);
  if(!silent)loading.begin();
  const guestCsrf=inject(GuestCsrf);
  const fetchToken=()=>http.get<{requestToken:string}>(base+'/auth/csrf',{context:new HttpContext().set(SILENT,true).set(ANONYMOUS,anonymous),transferCache:false});
  const guest=!state.isAuthenticated()&&!token&&typeof window!=='undefined';
  if(!guest)guestCsrf.clear();
  const send=!read && !req.context.get(MANUAL_CSRF)?(guest?guestCsrf.get(fetchToken):fetchToken()).pipe(switchMap(c=>next(r.clone({setHeaders:{'X-CSRF-TOKEN':c.requestToken}})))):next(r);
  return send.pipe(catchError((e:unknown)=>{
    if(guest&&e instanceof HttpErrorResponse&&[401,403].includes(e.status))guestCsrf.clear();
    if(!(e instanceof HttpErrorResponse)||e.status!==401||!token||!read||req.url.startsWith(base+'/auth/')||state.user()?.id!==owner)return throwError(()=>e);
    return from(state.token()!==token?Promise.resolve(true):auth.refresh()).pipe(switchMap(ok=>ok && state.token() && state.user()?.id===owner?next(r.clone({setHeaders:{Authorization:`Bearer ${state.token()}`}})):throwError(()=>e)));
  }),catchError((e:unknown)=>{if(!(e instanceof HttpErrorResponse))return throwError(()=>e);const p=normalize(e);if(!silent && ![400,401,409].includes(p.status))notices.show('error',p.detail);return throwError(()=>p)}),finalize(()=>{if(!silent)loading.end()}));
};
