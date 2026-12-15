---
description: Para lo que escuche en los puertos 5173 y 5080 (la web Vite y GymMarket.Api), sea o no de este proyecto, y todo proceso GymMarket.Api.
---

Apaga la API y la web.

1. Ejecuta `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/dev-down.ps1` (usa `pwsh` si existe). Para los procesos que escuchan en 5173 y 5080, y cualquier proceso `GymMarket.Api` que haya quedado.
2. Confirma con `netstat -ano | findstr LISTENING | findstr ":5080 :5173"` que los puertos quedaron libres y dímelo en una línea. Las ventanas de consola que abrió `/dev-up` quedan abiertas mostrando el último log; se cierran a mano.
