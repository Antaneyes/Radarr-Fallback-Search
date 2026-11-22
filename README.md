# Radarr Fallback Search

Bienvenido al repositorio oficial de **Radarr Fallback Search**. Este proyecto es una evolución personalizada de Radarr que introduce capacidades avanzadas de búsqueda con indexadores de respaldo (fallback).

## 🚀 Funcionalidades Principales

### 1. Indexadores de Fallback
Ahora puedes marcar cualquier indexador como "Fallback" en su configuración.
- **Búsqueda Automática:** Radarr primero consultará tus indexadores normales. Solo si no se encuentra ningún resultado válido (aprobado), se procederá a consultar los indexadores marcados como fallback de forma secuencial.
- **Reducción de Latencia:** Evita que indexadores lentos retrasen toda la búsqueda si ya tienes resultados válidos en tus fuentes principales.

### 2. Búsqueda Interactiva bajo demanda
En la pantalla de búsqueda interactiva de películas:
- Se añade un nuevo botón: **"Buscar en Fallback"**.
- Esto te permite realizar una búsqueda normal rápida y, solo si no encuentras lo que buscas, disparar la búsqueda en los indexadores de fallback con un solo clic.

### 3. Soporte MicroHD (mHD)
- **Detección:** reconoce `mHD`, `microHD`, `m720`, `m1080`, `m2160`, `m4k` y `muhd`, y les asigna su propia calidad (16 variantes mHD de HDTV, WEB-DL, WEBRip y Bluray).
- **Sincronización de perfiles:** al arrancar, las calidades mHD se añaden automáticamente a los perfiles existentes, para poder ordenarlas frente a las versiones normales.

### Carpetas con el título en español
No requiere ningún cambio en el código: Radarr permite indicar el idioma en el token del título. Formato de carpeta usado: `{Movie Title:es} ({Release Year})`.

## 🛠️ Instalación y Despliegue (Docker)

El `Dockerfile` de este repo compila Radarr completo (backend y UI) y genera una imagen basada en la de LinuxServer, con el programa original sustituido entero por esta versión:

```bash
docker build -t local/radarr-fallback:<versión> .
```

Después basta con usar esa imagen en el compose (`image: local/radarr-fallback:<versión>`), sin montar binarios. El `docker-compose.yml` del repo es un ejemplo que la construye directamente (`docker compose up -d --build`, o `launch_docker.bat` en Windows). La interfaz estará en `http://localhost:7878`.

> [!IMPORTANT]
> `LSIO_TAG` en el `Dockerfile` debe ser la versión de upstream en la que se basa el fork (p. ej. `7.0.3.10918-ls328`). Actualízala cada vez que se fusione una versión nueva de Radarr. El SDK del backend debe ser exactamente el que fija `global.json` (hoy .NET `10.0.404`), y el frontend se compila con Node 24, como la CI de upstream.

> [!WARNING]
> Las migraciones de base de datos propias del fork usan números a partir de 1000 para no chocar con las oficiales. La de los indexers de fallback era la 243 y pasó a ser la 1001 al fusionar Radarr 7, que usa la 243 para `mediainfo_multiple_streams`; `MigrationController` renumera la fila antigua de `VersionInfo` en las bases de datos existentes.

## 📂 Estructura del Proyecto

Basado en Radarr **7.0.3** (.NET 10).


Los cambios más importantes se encuentran en:
- `NzbDrone.Core/IndexerSearch/ReleaseSearchService.cs`: Lógica de despacho secuencial.
- `Radarr.Api.V3/Indexers/ReleaseController.cs`: Soporte para el parámetro `includeFallback`.
- `frontend/src/InteractiveSearch/InteractiveSearch.tsx`: Nueva UI para búsquedas manuales en fallback.
- `NzbDrone.Core/Parser/QualityParser.cs`, `NzbDrone.Core/Qualities/` y `NzbDrone.Core/Profiles/Qualities/QualityProfileService.cs`: calidades mHD y sincronización de perfiles.
- `NzbDrone.Core/Datastore/Migration/1001_add_is_fallback_to_indexers.cs` y `Migration/Framework/MigrationController.cs`: columna `IsFallback` y renumerado de la migración antigua.
- `Dockerfile`: Compilación del backend y la UI y generación de la imagen sobre la de LinuxServer.

---
*Este es el repositorio principal del proyecto **Radarr Fallback Search**. Basado en el código original de Radarr.*
