



## lokal utveckling
db körs i docker compose up db -d
api körs lokalt med dotnet watch run, eller f5 i vscode för debugging
React körs lokalt med npm run dev (Vite) med hot reload
Vite proxar /api till api så man slipper CORS-strul.

frontend appen skapades utan framework

## Security
- Using ASP.NET Core Identity with users and passwords (hashed) in the database. 
    - setting admin password for development with: dotnet user-secrets init && dotnet user-secrets set "Seed:AdminPassword" "<your password>"
    - the solutions shows that it is importaqnt to have authentication and authorization with support for different roles (admins and regular users). It could be made even more granular to authorize certain rows in the table based on requirements.
- Making sure there are no vulnerabilities - checking dotnet build output
- should use latest versions of everything, but staying with .net 10 for now

## TODO
- checking admin on client - could it be altered?

## Security TODO in future
- use different auth provider with MFA support
- better way to verify package vulnerabilities?
- security in an production environment:
    - run the API as an identity with RBAC implemented to only allow access to the database. And also make sure that the user in the database only has the permission it needs. Dont use the same identity as the user calling the API.


