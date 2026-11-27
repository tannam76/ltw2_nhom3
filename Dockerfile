FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CourseManagement.csproj ./
RUN dotnet restore CourseManagement.csproj
COPY . ./
RUN dotnet publish CourseManagement.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
EXPOSE 5023
ENTRYPOINT ["dotnet", "CourseManagement.dll"]
