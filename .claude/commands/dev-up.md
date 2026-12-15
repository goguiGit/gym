---
description: Levanta Gym Market en local (GymMarket.Api y la web React/Vite), cada uno en su ventana, y comprueba que responden.
argument-hint: [-SkipWeb] [-NoBrowser] [-TimeoutSeconds 120]
---

Levanta la API y la web y dime cómo ha quedado.

1. Ejecuta `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/dev-up.ps1 $ARGUMENTS` (usa `pwsh` si existe). Cada servicio se abre en su propia ventana de consola; el script espera a que cada uno responda antes de seguir y al final imprime las URLs. El primer arranque tarda más: la API compila y crea o migra la base `GymMarket` en LocalDB, y la web ejecuta `npm install`.
2. Si algún paso falla, lee el error del script (dice qué servicio no respondió y en qué URL) y mira la ventana de ese servicio. Causas habituales: LocalDB no está instalado o no está arrancado (`sqllocaldb start MSSQLLocalDB`); el puerto 5080 o 5173 está ocupado por una ejecución anterior (`scripts/dev-down.ps1` los libera); el SDK de .NET instalado no es el que fija `global.json`; Node es anterior a la versión 22.22.
3. Comprueba la cuenta de administrador con `dotnet user-secrets list --project src/GymMarket.Api`. Si falta `Admin:UserName` o `Admin:PasswordHash`, avisa de que la navegación funciona pero el login de administrador no, y remite a la sección "Admin account" de `README.md`. No crees ni cambies secretos, y no muestres sus valores.
4. Resume en español qué quedó arrancado, con las URLs: API (http://localhost:5080/api/muscles), web (http://localhost:5173) y login de administrador (http://localhost:5173/admin/login). Si se usó `-SkipWeb`, solo está la API.
5. Sugiere el siguiente paso: abrir http://localhost:5173 para probar, y `/dev-down` para apagar.
