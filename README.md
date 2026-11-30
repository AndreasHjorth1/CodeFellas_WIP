# Totalforsvaret

Prosjekt laget av gruppe 15, IS-202 Programmeringsprosjekt, UiA høsten 2026.

## Gruppe 12

| Kandidat | E-post | GitHub-brukernavn |
|:---:|:---:|:---:|
| Andreas Hjorth | [andreasnh@uia.no](mailto:andreasnh@uia.no) | [AndreasHjorth1](https://github.com/AndreasHjorth1) |
| Leart Hasanaj | [learth@uia.no](mailto:learth@uia.no) | [Lehas23](https://github.com/Lehas23) |
| Bjørn Tore Busk | [bjorntb@uia.no](mailto:bjorntb@uia.no) | [bj0rntore](https://github.com/bj0rntore) |
| Aryan Sarvarsen | [aryans@uia.no](mailto:aryans@uia.no) | [4ryanS](https://github.com/4ryanS) |
| Sigve Sørensen | [sigves@uia.no](mailto:sigves@uia.no) | [SigveSorensen](https://github.com/SigveSorensen) |
| Emil Rode | [emilro@uia.no](mailto:emilro@uia.no) | [Em1lRode](https://github.com/Em1lRode) |

## Prosjektmål

Målet med prosjektet er å utvikle en rask, pålitelig og brukervennlig webløsning for kriseberedskap i Totalforsvaret. Offentlige aktører registrerer behov, og ressursleverandører (privatpersoner, bedrifter og frivillige) registrerer ressursene de kan stille med. Koordinatorer og administratorer får oversikt over behov og ressurser i kart, matcher ressurser mot behov og følger statusen til behovet er løst.

## Videre dokumentasjon, systemarkitektur og testing

# Se [wikien](https://github.com/AndreasHjorth1/CodeFellas_WIP/wiki).

## Installasjon og oppsett

> [!CAUTION]
> ### 0. Forutsetninger
> - Docker Desktop kjører
> - Port 5027 er ledig (og 5028 hvis du bruker HTTPS)

> [!CAUTION]
> ### 1. Avhengigheter
> - [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
> - [Docker Desktop](https://www.docker.com/products/docker-desktop/)
> - Visual Studio 2022/2026 eller en annen editor med .NET-støtte (valgfritt)

### 2. Klon repoet
```
git clone https://github.com/MenaceInDisguise/CodeFellas_WIP.git
cd CodeFellas_WIP
```

### 3. Bygg og start prosjektet

#### Generelle steg
1. Sett passord for databasebrukeren til appen
2. Start databasen og appen
3. Migreringer, roller og testbrukere opprettes automatisk ved oppstart
4. Åpne appen i nettleseren

> [!IMPORTANT]
> #### 1. Kjør via Aspire fra terminalen (anbefalt)
>
> **Sett databasepassord** (én gang per maskin). Appen bruker en egen databasebruker, `appbruker`, med bare lese- og skrivetilgang til data, i stedet for root. Velg et passord uten apostrof (`'`):
> ```
> dotnet user-secrets set "Parameters:db-app-passord" "<velg et passord>" --project Prosjekt/Prosjekt.AppHost
> ```
> Passordet lagres bare på din maskin og kommer aldri med i git.
>
> **Sørg for at Docker kjører**, og start appen fra rotmappen i repoet:
> ```
> dotnet run --project Prosjekt/Prosjekt.AppHost
> ```
> Aspire-dashboardet åpnes i nettleseren. Vent til `mariadbcontainer` og `Prosjekt` står som *Running*.
>
> **Åpne appen** på http://localhost:5027, eller klikk på adressen til `Prosjekt` i dashboardet.

> [!IMPORTANT]
> #### 2. Kjør fra Visual Studio
>
> - Sett databasepassordet som i alternativ 1 (én gang per maskin).
> - Åpne `Prosjekt/Prosjekt.slnx`.
> - Høyreklikk `Prosjekt.AppHost` og velg **Set as Startup Project**.
> - Sørg for at Docker kjører, og trykk F5.
> - Aspire-dashboardet åpnes. Åpne appen på http://localhost:5027.

> [!IMPORTANT]
> #### 3. Manuell installasjon uten Aspire (ikke anbefalt)
>
> **Start MariaDB i Docker** (krever at port 3306 er ledig):
> ```
> docker run -d --name mapdb -p 3306:3306 -e MARIADB_ROOT_PASSWORD=<rootpassord> -e MARIADB_DATABASE=Mapdb mariadb:latest
> ```
>
> **Lag databasebrukeren til appen:**
> ```
> docker exec mapdb mariadb -u root -p<rootpassord> -e "CREATE USER IF NOT EXISTS 'appbruker'@'%' IDENTIFIED BY '<apppassord>'; GRANT SELECT, INSERT, UPDATE, DELETE ON Mapdb.* TO 'appbruker'@'%';"
> ```
>
> **Sett tilkoblingsstrengene og start appen** fra rotmappen (PowerShell):
> ```
> $env:ConnectionStrings__Mapdb = "Server=localhost;Port=3306;User ID=root;Password=<rootpassord>;Database=Mapdb"
> $env:ConnectionStrings__MapdbApp = "Server=localhost;Port=3306;User ID=appbruker;Password=<apppassord>;Database=Mapdb"
> dotnet run --project Prosjekt/Prosjekt --launch-profile http
> ```
> Appen åpnes på http://localhost:5032.

> [!IMPORTANT]
> #### HTTPS (valgfritt, gjelder alternativ 1 og 2)
> Lag et utviklersertifikat og lagre passordet én gang:
> ```
> dotnet dev-certs https -ep "$HOME/.aspnet/https/prosjekt.pfx" -p "<passord>" --trust
> dotnet user-secrets set "Parameters:https-passord" "<passord>" --project Prosjekt/Prosjekt.AppHost
> ```
> Appen er da også tilgjengelig på https://localhost:5028

### Mulige problemer og løsninger

**AppHost krasjer med «Mangler db-app-passord»**
- Passordet er ikke satt. Kjør `dotnet user-secrets set …` fra steg 3.

**`mariadbcontainer` er *Unhealthy*, eller loggen viser `Access denied for user`**
- Databasevolumet er laget med et eldre passord. Stopp AppHost og slett volumet (testdataene seedes på nytt):
  ```
  docker volume ls --filter name=mariadbcontainer
  docker volume rm <navn>
  ```

**Appen starter ikke, eller nettsiden svarer ikke**
- Sjekk at Docker Desktop kjører.
- Sjekk loggen til `Prosjekt` i Aspire-dashboardet.

**Appen stopper med «Mangler tilkoblingsstrengen»**
- Appen er startet uten Aspire. Start via `Prosjekt.AppHost`, eller sett tilkoblingsstrengene som i alternativ 3.

**Passordet for testbrukerne virker ikke**
- Bruk **Glemt passord**. Appen sender ingen ekte e-post, så tilbakestillingslenken skrives til loggen til `Prosjekt` i Aspire-dashboardet.

### 4. Testbrukere
Når appen kjører, kan du logge inn med en av testbrukerne for å se løsningen fra hver rolle. Nye brukere for koordinatorer og administratorer opprettes av administratoren.

| Brukernavn | Standardpassord | Rolle |
|---|---|---|
| `admin@beredt.local` | `Demo2026!` | Administrator |
| `koordinator@beredt.local` | `Demo2026!` | Koordinator |
| `user@beredt.local` | `Demo2026!` | Ressursleverandør |

> [!WARNING]
> Testbrukerne opprettes bare ved lokal kjøring. Passordet er kun for utvikling og skal aldri brukes i produksjon.

### 5. Kjøre testene
Fra mappen `Prosjekt`:
```
dotnet test
```
Testene kjøres også automatisk i GitHub Actions på hver pull request og push mot `main`.

## Arbeidsflyt

### Brancher
- Lag en egen branch for hver endring, med navnet ditt og hva du gjør: `Navn/hva-du-gjør`.
  - Eksempel: `Andreas/ny-forside`
- Lag en pull request mot `main`. Minst én annen på gruppen må godkjenne før merge, og CI må være grønn.

### Commit-meldinger
- Skriv kort og konkret hva som er endret, på norsk.
  - Eksempel: «Appen bruker appbruker i stedet for root, root bare til migreringer»

### Jobbe med brancher
Unngå vanlig `git pull` når en `push` blir avvist fordi remote er foran din lokale branch. Det lager en ekstra merge-commit. Bruk i stedet:
```
git fetch
git pull --rebase origin <branch-navn>
```

> [!WARNING]
> Ikke rebase commits som allerede er pushet, siden det endrer hashene og ødelegger for de andre.
>
> Ikke jobb med samme funksjon på flere brancher samtidig, da får dere merge-konflikter.
