# Stage 1: Build the application
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies
COPY ChokeOptimizationDataGenrator.csproj ./
RUN dotnet restore ChokeOptimizationDataGenrator.csproj

# Copy all project files and directories
COPY . ./
RUN dotnet publish ChokeOptimizationDataGenrator.csproj -c Release -o /app/publish

# Stage 2: Build the runtime image
FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS runtime
WORKDIR /app

# Copy published output from build stage
COPY --from=build /app/publish ./

# Copy configuration and data files to container
COPY appsettings.json ./
COPY appsettings.Development.json ./
COPY eventlogs.json ./
COPY eventlogs.csv ./

# Set environment variable to expose port
ENV ASPNETCORE_URLS="http://+:80"
EXPOSE 80

# Run the application
ENTRYPOINT ["dotnet", "ChokeOptimizationDataGenrator.dll"]
