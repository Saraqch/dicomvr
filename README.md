# DicomVR

Visualizador médico de tomografías (DICOM) con realidad virtual para la planificación quirúrgica.
Proyecto integrador de **Graficación por Computadora** (UMSS, Ingeniería Informática), Grupo 3:
Sara Quispe Choque y Kevin Paniagua.

[![core](https://github.com/Saraqch/dicomvr/actions/workflows/core.yml/badge.svg)](https://github.com/Saraqch/dicomvr/actions/workflows/core.yml)

Bases matemáticas (Iteración 0): https://saraqch.github.io/visor-dicom-vr/

## Estado

| Sprint | Épica | Estado |
|---|---|---|
| Sprint 0 (30 nov - 6 dic 2026) | Planificación y preparación de la infraestructura | Hecho: repositorio, núcleo con pruebas, CI/CD |
| Sprint 1 (7 - 13 dic 2026) | E1 Gestión de estudios DICOM | Hecho: carga de series, tensor en HU, vóxel → mm, metadatos anónimos |
| Sprint 2 (14 - 19 dic 2026) | E2 Visualización multiplanar, E3 Renderizado volumétrico, segmentación (HU-21), medir y trazar (HU-09, HU-10) | Planificado, release v0.2.0 el 19 dic |
| Sprint 3 (20 - 24 dic 2026) | E5 Realidad virtual, alerta de colisión (HU-11), exportación JSON (HU-13); alineación E4 como Could | Planificado, release 1.0 el 24 dic |

El tablero de planificación (Kanban con carriles por sprint, Definición de Listo y de Hecho) está en
[FigJam](https://www.figma.com/board/rej0dRsxr9mGxVK76zbC9h).
Los mockups de la aplicación de escritorio (cargar estudio, vista multiplanar, volumen 3D,
segmentación y planificación de trayectoria) están en
[Figma](https://www.figma.com/design/adx99RgsAp0AlHZYfFd7Nf).

Detalle en [docs/sprints/sprint-1.md](docs/sprints/sprint-1.md).

## Arquitectura

Hexagonal ligera (puertos y adaptadores) en un monorepo. El núcleo es un pipeline de etapas
(lectura DICOM → tensor HU → cortes → renderizado → segmentación → verificación de trayectorias →
exportación JSON) y cada etapa vive en su carpeta `Features/<Caso>` (slice vertical).

Es una aplicación de escritorio: no hay servidor ni base de datos.

| Parte del monorepo | Papel | Carpeta |
|---|---|---|
| Frontend | Interfaz de escritorio y VR en Unity: paneles, vistas de cortes, volumen 3D, controles OpenXR | `unity/Assets/DicomVR/` |
| Backend (núcleo) | Lógica en C# puro: dominio matemático, casos de uso y lector DICOM, sin Unity | `unity/Packages/com.umss.dicomvr.core/` |
| Herramientas | Proyectos .NET gemelos para pruebas rápidas y CLI | `dotnet/` |
| Persistencia | Archivos JSON del plan quirúrgico en una carpeta local (Sprint 3) | sin base de datos |

El núcleo es C# puro y se prueba sin abrir Unity. Decisión completa en
[docs/adr/0001-arquitectura.md](docs/adr/0001-arquitectura.md).

```
dicomvr/
├── unity/                                  proyecto Unity 6.3 LTS
│   ├── Packages/com.umss.dicomvr.core/     núcleo sin Unity (paquete UPM embebido)
│   │   ├── Runtime/Domain/                 vectores, matrices 4x4, geometría vóxel-mm, tensor HU, ventaneo
│   │   ├── Runtime/Application/            puertos y casos de uso (Features/LoadSeries, ...)
│   │   ├── Runtime/Dicom/                  adaptador: lector y escritor DICOM Part 10, carpeta
│   │   └── Tests/Editor/                   pruebas NUnit (se ejecutan en Unity y con dotnet)
│   └── Assets/DicomVR/                     adaptadores Unity: textura 3D, imagen de corte, demo
├── dotnet/                                 proyectos .NET gemelos, pruebas y CLI
├── docs/                                   ADR, sprints y especificaciones BDD
└── .github/workflows/                      CI/CD (dotnet + GameCI)
```

```
DicomVR.Core.Domain       ← sin dependencias
DicomVR.Core.Application  ← Domain
DicomVR.Core.Dicom        ← Domain, Application
DicomVR.Unity             ← Domain, Application, Dicom, UnityEngine
```

## Requisitos

- Unity Hub con **Unity 6.3 LTS** (módulo Windows Build Support).
- **.NET SDK 10** para las pruebas rápidas y la CLI.
- Git.

## Cómo empezar

```powershell
git clone https://github.com/Saraqch/dicomvr.git
cd dicomvr

# 1. Pruebas del núcleo (segundos, sin Unity)
dotnet test DicomVR.slnx

# 2. Generar un estudio sintético de prueba (sin datos de pacientes)
dotnet run --project dotnet/DicomVR.Cli -- phantom data/fantoma-torax 256 120

# 3. Inspeccionar cualquier carpeta DICOM desde la consola
dotnet run --project dotnet/DicomVR.Cli -- inspect data/fantoma-torax

# 4. Guardar un corte axial en PNG con un preset de ventana (pulmon, tejido o hueso)
dotnet run --project dotnet/DicomVR.Cli -- snapshot data/fantoma-torax out/corte.png medio pulmon
```

Para Unity: en Unity Hub, **Add project from disk** y elegir la carpeta `unity/`.
La primera vez Unity genera `Library/` y los archivos `.meta`; los `.meta` y los cambios en
`Packages/manifest.json` y `ProjectSettings/` se deben commitear.
Al pulsar Play aparece el panel de carga: elegir la carpeta `data/fantoma-torax`, cargar,
cambiar de corte y pasar el ratón sobre la imagen para ver vóxel → milímetros → HU.

Las pruebas del núcleo también se ven en Unity en **Window > General > Test Runner > EditMode**.

## Formatos soportados

Series de CT sin comprimir en *Explicit VR Little Endian* o *Implicit VR Little Endian*, píxeles de
16 bits en escala de grises. Las imágenes comprimidas (JPEG, JPEG 2000, RLE) se omiten con un aviso.
Para convertirlas: `gdcmconv --raw entrada.dcm salida.dcm`.

## Seguridad y privacidad

- El lector DICOM solo extrae una lista blanca de atributos técnicos; el nombre, el identificador
  y la fecha de nacimiento del paciente nunca se leen a memoria. El estudio se identifica con un
  seudónimo SHA-256 (`EST-XXXXXXXXXX`).
- Los archivos se tratan como entrada no confiable: límites de tamaño, verificación de límites en
  cada lectura y pruebas con archivos corruptos.
- `*.dcm`, `data/` y `out/` están en `.gitignore`: **nunca** se suben estudios de pacientes.
- La CI usa permisos mínimos y los secretos de Unity solo como *secrets* del repositorio.

## Flujo de trabajo (Scrumban)

- Ramas: `main` (entregas), `dev` (desarrollo e integración).
- Commits en inglés con [Conventional Commits](https://www.conventionalcommits.org/):
  `feat(dicom): ...`, `test(domain): ...`, `docs: ...`.
- Cada historia entra a `dev` con un pull request revisado por el otro integrante y la CI en verde.

## CI/CD

| Workflow | Cuándo | Qué hace |
|---|---|---|
| `core` | cada push y PR | compila el núcleo como C# 9, ejecuta las pruebas NUnit y mide la carga de un estudio de 512×512×300 |
| `unity` | PR, `main`, `dev`, tags `v*` | Unity Test Runner (EditMode) y build de Windows con GameCI; requiere los secrets `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` |

Los builds de Unity corren en contenedores Docker de GitHub Actions, así no ocupan espacio en las
computadoras del equipo.
