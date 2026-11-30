#if DEBUG
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SweetCreamAndGrill.Application.Features.Authentication;
using SweetCreamAndGrill.Infrastructure.Persistence;

namespace SweetCreamAndGrill.Infrastructure.Identity;

public static class LocalAdminRecovery
{
    public static async Task<bool> RunAsync(IServiceProvider services)
    {
        if (!OperatingSystem.IsWindows() || Console.IsInputRedirected || Console.IsOutputRedirected ||
            !services.GetRequiredService<AuthenticationEnvironment>().IsDevelopment) return false;
        var db = services.GetRequiredService<ApplicationDbContext>();
        var connection = db.Database.GetDbConnection();
        var target = new SqlConnectionStringBuilder(connection.ConnectionString);
        if (!target.IntegratedSecurity || !string.IsNullOrEmpty(target.AttachDBFilename) || target.UserInstance ||
            !string.Equals(target.DataSource,@"(localdb)\MSSQLLocalDB",StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(target.InitialCatalog,"SweetCreamAndGrillDb",StringComparison.OrdinalIgnoreCase)) return false;
        await db.Database.OpenConnectionAsync();
        await using var verify = connection.CreateCommand();
        verify.CommandText = "SELECT COUNT(*) FROM sys.databases WHERE database_id=DB_ID() AND name=N'SweetCreamAndGrillDb' AND owner_sid=SUSER_SID(ORIGINAL_LOGIN()) AND SERVERPROPERTY('IsLocalDB')=1";
        if (!Equals(await verify.ExecuteScalarAsync(),1)) return false;
        Console.Write("Existing local Admin email: ");
        var email = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(email)) return false;
        Console.WriteLine("This resets the password and revokes sessions for this Admin in SweetCreamAndGrillDb only.");
        Console.Write("New password: "); var password = ReadHidden();
        Console.Write("Confirm new password: "); var confirmation = ReadHidden();
        if (password.Length == 0 || password != confirmation) return false;
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var user = await users.FindByEmailAsync(email);
        if (user is not { IsActive:true } || !await users.IsInRoleAsync(user,Roles.Admin)) return false;
        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user,token,password);
        if (!result.Succeeded) return false;
        await AuthService.Revoke(db,user.Id,"password-reset",CancellationToken.None);
        await tx.CommitAsync();
        return true;
    }

    private static string ReadHidden()
    {
        var buffer = new char[128]; var length = 0;
        try
        {
            while (true)
            {
                var key = Console.ReadKey(intercept:true);
                if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return new string(buffer,0,length); }
                if (key.Key == ConsoleKey.Escape) throw new OperationCanceledException();
                if (key.Key == ConsoleKey.Backspace) { if (length > 0) buffer[--length] = '\0'; continue; }
                if (char.IsControl(key.KeyChar)) continue;
                if (length == buffer.Length) throw new InvalidOperationException("Password exceeds 128 characters.");
                buffer[length++] = key.KeyChar;
            }
        }
        finally { Array.Clear(buffer); }
    }
}
#endif
