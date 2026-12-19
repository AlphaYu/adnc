# EF Core repository unit tests

This project contains database-independent repository and unit-of-work behavior tests. SQLite is used as a lightweight relational test provider; these tests do not verify MySQL provider behavior.

Run the tests with:

```powershell
dotnet test tests\Unit\Adnc.Infra.Repository.EfCore.UnitTests\Adnc.Infra.Repository.EfCore.UnitTests.csproj -v minimal
```

MySQL-specific behavior and provider integration tests are in `Adnc.Infra.Repository.EfCore.MySql.IntegrationTests`.
