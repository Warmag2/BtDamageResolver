mkdir CustomNugets
del BtDamageResolver\src\BtDamageResolver.Api\bin\Release\Faemiyah.BtDamageResolver.Api.*.nupkg
dotnet build BtDamageResolver\BtDamageResolver.slnx -c Release
copy BtDamageResolver\src\BtDamageResolver.Api\bin\Release\*.nupkg CustomNugets
