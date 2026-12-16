FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Project.slnx ./
COPY src/Sporim.Domain/Sporim.Domain.csproj src/Sporim.Domain/
COPY src/Sporim.Application/Sporim.Application.csproj src/Sporim.Application/
COPY src/Sporim.Infrastructure/Sporim.Infrastructure.csproj src/Sporim.Infrastructure/
COPY src/Sporim.Api/Sporim.Api.csproj src/Sporim.Api/
COPY tests/Sporim.Domain.Tests/Sporim.Domain.Tests.csproj tests/Sporim.Domain.Tests/
COPY tests/Sporim.Application.Tests/Sporim.Application.Tests.csproj tests/Sporim.Application.Tests/
COPY tests/Sporim.Infrastructure.Tests/Sporim.Infrastructure.Tests.csproj tests/Sporim.Infrastructure.Tests/
COPY tests/Sporim.Api.Tests/Sporim.Api.Tests.csproj tests/Sporim.Api.Tests/
RUN dotnet restore Project.slnx

COPY . ./
RUN dotnet publish src/Sporim.Api/Sporim.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Sporim.Api.dll"]
