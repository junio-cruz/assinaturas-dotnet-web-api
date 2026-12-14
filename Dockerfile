# --- Estágio 1: Build e Publish ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia os arquivos .csproj preservando a estrutura de pastas para cachear o restore
COPY src/Assinaturas.Api/Assinaturas.Api.csproj src/Assinaturas.Api/
COPY src/Assinaturas.Application/Assinaturas.Application.csproj src/Assinaturas.Application/
COPY src/Assinaturas.Domain/Assinaturas.Domain.csproj src/Assinaturas.Domain/
COPY src/Assinaturas.Infrastructure/Assinaturas.Infrastructure.csproj src/Assinaturas.Infrastructure/

RUN dotnet restore src/Assinaturas.Api/Assinaturas.Api.csproj

# Copia todo o restante do código-fonte
COPY . .

RUN dotnet publish src/Assinaturas.Api/Assinaturas.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# --- Estágio 2: Runtime ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Cria diretório para persistir o SQLite via volume
RUN mkdir -p /app/data && chown -R app:app /app
USER app

# Porta padrão do ASP.NET Core no container (8080) e conexão SQLite apontando para o volume
ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/assinaturas.db"

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Assinaturas.Api.dll"]