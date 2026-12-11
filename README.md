# Tsukiden Finance Application Portal (WinForms, .NET 8, EF Core, SQL Server)
Run: set the connection string in appsettings.json, then `dotnet run`. The DB is created on first start.
Seed logins: admin / employee, password `ChangeMe!123` (change immediately).

**Password storage:** passwords are stored as plaintext in the `Password` column, as requested, so they can be read directly in the database.
