



## lokal utveckling
db körs i docker compose up db -d
api körs lokalt med dotnet watch run, eller f5 i vscode för debugging
React körs lokalt med npm run dev (Vite) med hot reload
Vite proxar /api till api så man slipper CORS-strul.

frontend appen skapades utan framework

Scalar is used for development only, to be able to test the endpoints

Integration tests - run them in CI/CD


## How To use
- run docker compose
- set admin password before starting the app
- set user password before starting the app

## Security
- The solution uses HTTP but should use HTTPS in production
- Using ASP.NET Core Identity with users and passwords (hashed) in the database. 
    - this is only to show that it is important to have auth, in a real world scenario 
    - setting admin password for development with: dotnet user-secrets init && dotnet user-secrets set "Seed:AdminPassword" "<your password>"
    - the solutions shows that it is importaqnt to have authentication and authorization with support for different roles (admins and regular users). It could be made even more granular to authorize certain rows in the table based on requirements.
    - Rate limiting for large amounts of login attempts to different users
    - Brute force attack prevention for one login: the account is locked for 5 minutes after 5 failed logins.
    - For this demo, account registration is turned off since it does not contain any email validation. The same goes for token refresh, password reset and 2FA.
- Making sure there are no vulnerabilities - checking dotnet build output
- should use latest versions of everything, but staying with .net 10 for now
- Frontend validation: Mosly for user experience, since the frontend isn't securable anyway.
    - Hiding functionality for admin roles is cosmetic only, the real security check is happening in the API.
- API validation: Uses SQL parameters to prevent SQL injection attacks. The database has the same field length limits. 
- The API invalidates the session on the server on logout, and it validates the auth cookies security stamp on each request. This to prevent the cookie to be used by another user on a shared computer.
- Integration tests

## TODO
- checking admin on client - could it be altered?

## Security TODO in future
- use different auth provider with MFA support
- better way to verify package vulnerabilities?
- security in an production environment:
    - run the API as an identity with RBAC implemented to only allow access to the database. And also make sure that the user in the database only has the permission it needs. Dont use the same identity as the user calling the API.


## In production
- monitor vulnerabilities
