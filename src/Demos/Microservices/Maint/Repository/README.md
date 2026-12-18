dotnet ef migrations add Maint --project Repository\Adnc.Demo.Maint.Repository.csproj --startup-project Api\Adnc.Demo.Maint.Api.csproj
dotnet ef database update --project Repository\Adnc.Demo.Maint.Repository.csproj --startup-project Api\Adnc.Demo.Maint.Api.csproj
