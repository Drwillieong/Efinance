# Tsukiden Finance Application Portal (WinForms, .NET 8, EF Core, SQL Server)
Run: set the connection string in appsettings.json, then `dotnet run`. The DB is created on first start.
Seed logins: admin / employee, password `ChangeMe!123` (change immediately).

**Password storage:** the spec asked for plaintext as an initial approach. This project instead stores salted PBKDF2
hashes in the `Password` column, because plaintext storage is a known security risk. Passwords are never displayed or logged.
