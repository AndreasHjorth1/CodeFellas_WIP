var builder = DistributedApplication.CreateBuilder(args);

var mariadb = builder.AddMySql("mariadbcontainer")
                     .WithImage("mariadb", "latest")
                     .WithDataVolume();

/// <summary>
/// Appen bruker en egen databasebruker i stedet for root.
/// Passordet settes én gang med:
/// dotnet user-secrets set "Parameters:db-app-passord" "<passord>" --project Prosjekt/Prosjekt.AppHost
/// </summary>
var appPassord = builder.AddParameter("db-app-passord", secret: true);
var appPassordVerdi = builder.Configuration["Parameters:db-app-passord"]
    ?? throw new InvalidOperationException(
        "Mangler db-app-passord. Sett det med dotnet user-secrets (se kommentaren over).");

/// <summary>
/// Kjøres av Aspire som root hver gang databasen starter, så den er trygg å kjøre flere ganger.
/// appbruker får bare lese og endre data i Mapdb, ikke lage eller slette tabeller.
/// </summary>
var Mapdb = mariadb.AddDatabase("Mapdb")
    .WithCreationScript($"""
          CREATE DATABASE IF NOT EXISTS `Mapdb`;
          CREATE USER IF NOT EXISTS 'appbruker'@'%' IDENTIFIED BY '{appPassordVerdi}';
          ALTER USER 'appbruker'@'%' IDENTIFIED BY '{appPassordVerdi}';
          GRANT SELECT, INSERT, UPDATE, DELETE ON `Mapdb`.* TO 'appbruker'@'%';
          """);

/// <summary>
/// Tilkoblingsstreng for appbruker. Appen bruker denne til alt vanlig arbeid.
/// Root (Mapdb) brukes bare til migreringer ved oppstart.
/// </summary>
var MapdbApp = builder.AddConnectionString("MapdbApp", ReferenceExpression.Create(
    $"Server={mariadb.Resource.Host};Port={mariadb.Resource.Port};User ID=appbruker;Password={appPassord};Database=Mapdb"));

var webApp = builder.AddDockerfile(
    "Prosjekt",
    "..",
    "Prosjekt/Dockerfile")
    .WithHttpEndpoint(
        port: 5027,
        targetPort: 8080)
    .WithReference(Mapdb)
    .WithReference(MapdbApp)
    /// <summary>
    /// Venter til databasen er klar, så appbruker finnes før appen kobler til
    /// </summary>
    .WaitFor(Mapdb)
    /// <summary>
    /// Seeder testbrukere og testdata ved lokal kjøring via Aspire
    /// </summary>
    .WithEnvironment("SeedDemoData", "true");

/// <summary>
/// HTTPS brukes bare når sertifikatet finnes, så appen også starter uten.
/// Lag sertifikatet og lagre passordet én gang:
/// dotnet dev-certs https -ep "$HOME/.aspnet/https/prosjekt.pfx" -p "<passord>" --trust
/// dotnet user-secrets set "Parameters:https-passord" "<passord>" --project Prosjekt/Prosjekt.AppHost
/// </summary>
var certificateDirectory = builder.Configuration["Https:Sertifikatmappe"]
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".aspnet", "https");

if (File.Exists(Path.Combine(certificateDirectory, "prosjekt.pfx")))
{
    var certificatePassword = builder.AddParameter("https-passord", secret: true);

    webApp
        .WithHttpsEndpoint(
            port: 5028,
            targetPort: 8443)
        .WithBindMount(certificateDirectory, "/https", isReadOnly: true)
        .WithEnvironment("ASPNETCORE_HTTPS_PORTS", "8443")
        /// <summary>
        /// Porten UseHttpsRedirection sender nettleseren til, sett utenfra containeren
        /// </summary>
        .WithEnvironment("ASPNETCORE_HTTPS_PORT", "5028")
        .WithEnvironment("Kestrel__Certificates__Default__Path", "/https/prosjekt.pfx")
        .WithEnvironment("Kestrel__Certificates__Default__Password", certificatePassword);
}

builder.Build().Run();
