dotnet ef migrations add Ord --project Repository\Adnc.Demo.Ord.Repository.csproj --startup-project Api\Adnc.Demo.Ord.Api.csproj
dotnet ef database update --project Repository\Adnc.Demo.Ord.Repository.csproj --startup-project Api\Adnc.Demo.Ord.Api.csproj
