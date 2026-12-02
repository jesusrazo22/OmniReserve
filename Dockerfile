FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["OmniReserve.slnx", "./"]
COPY ["OmniReserve.Api/OmniReserve.Api.csproj", "OmniReserve.Api/"]
COPY ["OmniReserve.Application/OmniReserve.Application.csproj", "OmniReserve.Application/"]
COPY ["OmniReserve.Domain/OmniReserve.Domain.csproj", "OmniReserve.Domain/"]
COPY ["OmniReserve.Infrastructure/OmniReserve.Infrastructure.csproj", "OmniReserve.Infrastructure/"]
COPY ["OmniReserve.IntegrationTests/OmniReserve.IntegrationTests.csproj", "OmniReserve.IntegrationTests/"]
COPY ["OmniReserve.UnitTests/OmniReserve.UnitTests.csproj", "OmniReserve.UnitTests/"]
RUN dotnet restore "OmniReserve.slnx"
COPY . .
WORKDIR "/src/OmniReserve.Api"
RUN dotnet build "OmniReserve.Api.csproj" -c Release -o /app/build
RUN dotnet publish "OmniReserve.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OmniReserve.Api.dll"]
