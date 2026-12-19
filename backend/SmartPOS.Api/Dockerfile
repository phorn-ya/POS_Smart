FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SmartPOS.Api/SmartPOS.Api.csproj SmartPOS.Api/
COPY SmartPOS.Application/SmartPOS.Application.csproj SmartPOS.Application/
COPY SmartPOS.Domain/SmartPOS.Domain.csproj SmartPOS.Domain/
COPY SmartPOS.Infrastructure/SmartPOS.Infrastructure.csproj SmartPOS.Infrastructure/
RUN dotnet restore SmartPOS.Api/SmartPOS.Api.csproj

COPY . .
RUN dotnet publish SmartPOS.Api/SmartPOS.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /out ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "SmartPOS.Api.dll"]
