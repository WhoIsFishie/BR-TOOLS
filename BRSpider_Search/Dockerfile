#See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/runtime:7.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:7.0 AS build
WORKDIR /src
COPY ["BRSpider/BRSpider.csproj", "BRSpider/"]
COPY ["Hydra.Scrapper.Lib/Hydra.Scrapper.Lib.csproj", "Hydra.Scrapper.Lib/"]
RUN dotnet restore "BRSpider/BRSpider.csproj"
COPY . .
WORKDIR "/src/BRSpider"
RUN dotnet build "BRSpider.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "BRSpider.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "BRSpider.dll"]