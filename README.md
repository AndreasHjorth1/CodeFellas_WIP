# Totalforsvaret

Prosjekt laget av gruppe 12, IS-202 Programmeringsprosjekt, UiA høsten 2026.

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

# Videre dokumentasjon, systemarkitektur og testing

# Se [wikien](https://github.com/AndreasHjorth1/CodeFellas_WIP/wiki).

## Installasjon og oppsett

Stegene under er skrevet for Windows og testet på en maskin uten prosjektet fra før. Alle kommandoer skrives i **PowerShell**: trykk på Start-knappen, skriv `PowerShell` og trykk Enter.

> [!CAUTION]
> ### 0. Forutsetninger
> - Du har internett (første oppstart laster ned Docker-images og NuGet-pakker)
> - Port 5027 er ledig

> [!CAUTION]
> ### 1. Avhengigheter
> - .NET SDK 10
> - Docker Desktop
> - Git
>
> **Start Docker Desktop** og vent til det står **Engine running** nederst til venstre i vinduet. Docker må kjøre hele tiden mens appen brukes.

### 2. Last ned prosjektet

Gå til mappen der du vil ha prosjektet, for eksempel Dokumenter:
```
cd $HOME\Documents
```
Last ned prosjektet og gå inn i mappen:
```
git clone https://github.com/AndreasHjorth1/CodeFellas_WIP.git
cd CodeFellas_WIP
```
Alle kommandoene videre skal kjøres fra denne mappen (`CodeFellas_WIP`).

### 3. Sett passord for databasen

Appen bruker en egen databasebruker med begrensede rettigheter. Passordet til den må settes én gang per maskin. Du velger passordet selv. Bruk bare bokstaver og tall, ikke apostrof (`'`):
```
dotnet user-secrets set "Parameters:db-app-passord" "VelgEtPassord123" --project Prosjekt/Prosjekt.AppHost
```
Det skal stå `Successfully saved Parameters:db-app-passord to the secret store.`

Passordet lagres bare på din maskin, aldri i prosjektet.

### 4. Start appen


> [!IMPORTANT]
> <details>
> <summary><b>Alternativ 1: Fra PowerShell (anbefalt)</b></summary>
>
> ```
> dotnet run --project Prosjekt/Prosjekt.AppHost
> ```
> - **Første gang tar dette noen minutter**, fordi prosjektet bygges og databasen lastes ned.
> - Får du spørsmål om å stole på et utviklersertifikat, trykk **Ja**.
> - Når det er klart, står det `Dashboard: https://localhost:…/login?t=…` i PowerShell. Hold inne **Ctrl** og klikk på lenken for å åpne Aspire-dashboardet. Der ser du at `mariadbcontainer` og `Prosjekt` står som *Running*.
> - **Åpne appen på http://localhost:5027**
> - La PowerShell-vinduet stå åpent mens du bruker appen. Trykk **Ctrl + C** i vinduet for å stoppe appen.
>
> </details>

> [!IMPORTANT]
> <details>
> <summary><b>Alternativ 2: Fra Visual Studio</b></summary>
>
> - Gjør steg 1–3 først.
> - Åpne filen `Prosjekt/Prosjekt.slnx` i Visual Studio 2022 eller nyere.
> - Høyreklikk prosjektet `Prosjekt.AppHost` i Solution Explorer og velg **Set as Startup Project**.
> - Trykk **F5**. Aspire-dashboardet åpnes i nettleseren.
> - Åpne appen på http://localhost:5027
>
> </details>

### 5. Logg inn

Ved første oppstart opprettes databasen, eksempeldata og tre testbrukere automatisk. Logg inn med en av dem for å se løsningen fra hver rolle:

| Brukernavn | Passord | Rolle | Kommer til |
|---|---|---|---|
| `admin@beredt.local` | `Demo2026!` | Administrator | Oversikt med kart, behov, ressurser, logg og «Opprett bruker» |
| `koordinator@beredt.local` | `Demo2026!` | Koordinator | Som administrator, men uten «Opprett bruker» |
| `user@beredt.local` | `Demo2026!` | Ressursleverandør | Mine ressurser |

Nye ressursleverandører kan registrere seg selv via **Registrer**. Koordinatorer og administratorer opprettes av en administrator. Mer om roller og navigering står i [wikien](https://github.com/AndreasHjorth1/CodeFellas_WIP/wiki/Brukere-og-funksjonalitet).

> [!WARNING]
> Testbrukerne og passordet er kun for utvikling og skal aldri brukes i produksjon.

### 6. Se inn i databasen (valgfritt)

Se [Tilgang til databasen](https://github.com/AndreasHjorth1/CodeFellas_WIP/wiki/Konfigurasjon#tilgang-til-databasen) i wikien.

### Mulige problemer og løsninger

**`dotnet`, `docker` eller `git` blir ikke funnet**
- Programmet er ikke installert, eller PowerShell ble åpnet før installasjonen. Lukk PowerShell og åpne det på nytt.

**Feilmelding: «Mangler db-app-passord»**
- Passordet fra steg 3 er ikke satt. Kjør kommandoen i steg 3 fra mappen `CodeFellas_WIP`, og start på nytt.

**Feilmelding om at Docker ikke kjører, eller ingenting skjer etter «Connecting to AppHost»**
- Start Docker Desktop og vent til det står **Engine running**. Start appen på nytt.

**`mariadbcontainer` er *Unhealthy*, eller loggen viser `Access denied for user`**
- Databasen er laget med et gammelt passord. Stopp appen med Ctrl + C, slett databasen og start på nytt (eksempeldataene lages på nytt):
  ```
  docker volume ls --filter name=mariadbcontainer
  ```
  ```
  docker volume rm <navnet fra kommandoen over>
  ```

**Siden http://localhost:5027 svarer ikke**
- Vent til `Prosjekt` står som *Running* i dashboardet. Se loggen ved å klikke på `Prosjekt` i dashboardet.
- Sjekk at ikke et annet program bruker port 5027.

**Passordet for testbrukerne virker ikke**
- Bruk **Glemt passord** på innloggingssiden. Appen sender ingen ekte e-post. Lenken for nytt passord står i loggen til `Prosjekt` i Aspire-dashboardet.

### Kjøre testene
Fra mappen `CodeFellas_WIP`:
```
cd Prosjekt
dotnet test
```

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
