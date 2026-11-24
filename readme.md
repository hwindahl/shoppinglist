



## lokal utveckling
db körs i docker compose up db -d
api körs lokalt med dotnet watch run, eller f5 i vscode för debugging
React körs lokalt med npm run dev (Vite) med hot reload
Vite proxar /api till api så man slipper CORS-strul.

frontend appen skapades utan framework