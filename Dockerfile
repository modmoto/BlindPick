FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY ["src/BlindPick.Adapters.Mongo/BlindPick.Adapters.Mongo.csproj", "src/BlindPick.Adapters.Mongo/"]
COPY ["src/BlindPick.Adapters.Rest/BlindPick.Adapters.Rest.csproj", "src/BlindPick.Adapters.Rest/"]
COPY ["src/BlindPick.Application/BlindPick.Application.csproj", "src/BlindPick.Application/"]
COPY ["src/BlindPick.Contracts/BlindPick.Contracts.csproj", "src/BlindPick.Contracts/"]
COPY ["src/BlindPick.Domain/BlindPick.Domain.csproj", "src/BlindPick.Domain/"]
COPY ["src/BlindPick.Web/BlindPick.Web.csproj", "src/BlindPick.Web/"]
RUN dotnet restore "src/BlindPick.Adapters.Rest/BlindPick.Adapters.Rest.csproj"
COPY . .

FROM build AS publish
RUN dotnet publish "src/BlindPick.Adapters.Rest/BlindPick.Adapters.Rest.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
# app (API + Blazor WASM)
ENV ASPNETCORE_HTTP_PORTS=80
USER $APP_UID
ENTRYPOINT ["dotnet", "BlindPick.Adapters.Rest.dll"]
