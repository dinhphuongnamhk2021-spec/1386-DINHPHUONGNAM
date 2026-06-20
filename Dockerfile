FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 10000

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["webanhang/webanhang.csproj", "webanhang/"]
RUN dotnet restore "webanhang/webanhang.csproj"
COPY . .
WORKDIR "/src/webanhang"
RUN dotnet build "webanhang.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "webanhang.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:10000
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "webanhang.dll"]
