dotnet ef migrations add Whse --project Repository\Adnc.Demo.Whse.Repository.csproj --startup-project Api\Adnc.Demo.Whse.Api.csproj
dotnet ef database update --project Repository\Adnc.Demo.Whse.Repository.csproj --startup-project Api\Adnc.Demo.Whse.Api.csproj
