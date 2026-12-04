# Sprint 1: Gestión de estudios DICOM (Épica E1)

- **Fechas:** lunes 7 al domingo 13 de diciembre de 2026 (una semana)
- **Equipo:** Sara Quispe Choque (Product Owner, núcleo matemático), Kevin Paniagua (facilitador del flujo, carga DICOM y Unity)
- **Objetivo del sprint:** que el sistema cargue una serie DICOM de tomografía, la convierta en un tensor 3D en unidades Hounsfield ubicado en milímetros del paciente y muestre sus metadatos sin datos personales.
- **Release:** v0.1.0, 14 de diciembre de 2026

## 1. Sprint Planning

### 1.1 Trazabilidad Épica → Requerimiento → Historia

**Épica E1:** desarrollar el módulo de gestión de estudios DICOM, que construya el tensor 3D en unidades Hounsfield ubicado en milímetros del paciente, para trabajar con medidas reales y sin datos personales.

```
E1 Gestión de estudios DICOM  (OE1)
├── RF-01 Cargar una serie DICOM desde una carpeta y ordenar los cortes ── HU-01
├── RF-02 Construir el tensor 3D en HU y la matriz vóxel → mm ─────────── HU-02
└── RF-03 Mostrar metadatos con los datos del paciente anonimizados ───── HU-17
```

### 1.2 Sprint Backlog

| ID | Elemento | Tipo | Puntos | Responsable | Estado |
|---|---|---|---|---|---|
| HU-02 | Posición de cada vóxel en milímetros (matriz 4×4 e inversa) | Historia | 3 | Sara | Hecho |
| HU-01 | Cargar una serie DICOM desde una carpeta y ordenar los cortes | Historia | 5 | Kevin | Hecho |
| HU-17 | Metadatos del estudio sin datos personales | Historia | 2 | Kevin | Hecho |
| T-01 | Proyecto Unity 6.3 con el paquete del núcleo y visor de cortes de prueba | Tarea | 3 | Kevin | Hecho (validar al abrir en Unity) |
| T-05 | Estudio de prueba: fantoma sintético de tórax | Tarea | 2 | Kevin | Hecho |
| | **Total** | | **15** | | |

Las tareas de infraestructura (T-02 repositorio y convenciones de commits, T-03 núcleo en C# puro con proyecto de pruebas y T-06 CI/CD en GitHub Actions) se hicieron en el Sprint 0 de planificación y preparación de la infraestructura (30 de noviembre al 6 de diciembre) y no cuentan en este sprint.

### 1.3 Criterios de aceptación

Escritos en Gherkin en [docs/bdd/E1-gestion-de-estudios.feature](../bdd/E1-gestion-de-estudios.feature).
Cada escenario tiene una prueba NUnit con el mismo nombre.

### 1.4 Definición de Hecho

1. Prueba escrita antes del código (TDD) para la lógica del núcleo.
2. `dotnet test DicomVR.slnx` en verde, local y en la CI.
3. Pull request revisado por el otro integrante.
4. Sin datos de pacientes en el repositorio.
5. Tarjeta movida a "Hecho" en el tablero.

## 2. Ejecución (tablero Kanban)

Límites de WIP: Listo 4, En progreso 2 (una por integrante), En revisión 2.

| Día | Trabajo |
|---|---|
| Lun 7 dic | Planificación (1 h). Prueba roja de HU-02 sobre el núcleo preparado en el Sprint 0. |
| Mar 8 dic | HU-02 en verde: `Vector3d`, `Matrix4x4d` (inversa por Gauss-Jordan), `VolumeGeometry`. Lector DICOM Part 10 (Kevin). |
| Mié 9 dic | HU-01: caso de uso `LoadSeries` (orden por normal, espaciado, validaciones). Tensor HU y ventaneo. |
| Jue 10 dic | HU-17: seudónimo SHA-256, lista blanca de etiquetas, pruebas con archivos corruptos. Adaptadores Unity. |
| Vie 11 dic | T-05 fantoma, CLI `inspect`, prueba de rendimiento RNF-03. Revisión cruzada de PRs. |
| Sáb 12 dic | Abrir el proyecto en Unity 6.3, commitear `.meta`, demo en Play. Configurar licencia en GitHub. |
| Dom 13 dic | Sprint Review y Retrospectiva. |

## 3. Incremento (lo que se entrega)

| Componente | Archivo principal | Temas de la materia |
|---|---|---|
| Vector y matriz 4×4 en coordenadas homogéneas, inversa | `Runtime/Domain/Math/` | 3.3, 3.4, 3.5 |
| Geometría vóxel ↔ paciente (LPS, mm), punto en caja | `Runtime/Domain/Volume/VolumeGeometry.cs` | 3.2, 3.5, 3.11 |
| Tensor en HU, umbral y volumen de una región | `Runtime/Domain/Volume/HounsfieldVolume.cs` | 3.1 |
| Reescalado a HU y ventaneo con presets | `Runtime/Domain/Imaging/` | 3.1 |
| Caso de uso Cargar serie (slice vertical) | `Runtime/Application/Features/LoadSeries/` | 3.2 |
| Lector y escritor DICOM Part 10 | `Runtime/Dicom/` | - |
| Textura 3D R16 para el ray casting del Sprint 3 | `Assets/DicomVR/Runtime/Rendering/` | 3.7 |
| Visor de cortes axiales con lectura vóxel → mm → HU | `Assets/DicomVR/Runtime/Presentation/` | 3.10 |
| CLI: fantoma sintético, inspección y corte en PNG | `dotnet/DicomVR.Cli/` | - |

### Métricas

| Métrica | Valor |
|---|---|
| Pruebas automáticas del núcleo | 58 (NUnit), más 7 casos de los adaptadores Unity |
| Carga de un estudio de 512×512×300 (RNF-03, objetivo < 20 s) | 0,7 s en la computadora de desarrollo |
| Error de la conversión vóxel → mm (RNF-04, objetivo < 0,01 mm) | < 1e-9 mm en las pruebas |
| Verificación con un CT real (`CT_small.dcm` de pydicom) | Rango HU -896 .. 1167, igual al calculado con pydicom |
| Throughput | 5 tarjetas terminadas |

## 4. Sprint Review (13 de diciembre)

> Borrador preparado antes de la reunión: confirmar o corregir con lo que pase en la revisión.

Demostración:

1. `dotnet test DicomVR.slnx`: todas las pruebas en verde.
2. `dicomvr phantom data/fantoma-torax` y `dicomvr inspect data/fantoma-torax`: tensor, tamaño del vóxel, rango HU y seudónimo.
3. `dicomvr snapshot data/fantoma-torax out/corte.png medio pulmon` (y `tejido`, `hueso`): el mismo corte con los tres presets de ventana, sin abrir Unity.
4. Unity, Play: cargar la carpeta, recorrer los cortes, cambiar entre pulmón, tejido blando y hueso, y pasar el ratón por el tumor del fantoma para leer su posición en milímetros y su HU.
5. Una carpeta con una imagen comprimida: el sistema la omite y lo informa.

Cambios al Product Backlog acordados:

- La persistencia en base de datos (antes E6, HU-12, HU-16, HU-18) pasa a **Could**: la versión 1.0 guarda los planes en JSON (RF-15). Ver ADR-0001.
- Se agrega T-07 "soporte de DICOM comprimido" como **Could**.
- Sin base de datos, guardar el estudio procesado (HU-12) y listar estudios y planes (HU-16) pasan a **Won't (v1.0)**; el plan se sigue exportando en JSON (HU-13), como pide la propuesta. También salen el actor Administrador y el caso de uso CU-08.

## 5. Sprint Retrospective

> Borrador con observaciones del sprint: completar en la retrospectiva del 13 de diciembre.

| Qué funcionó | Qué no funcionó | Qué cambiamos en el Sprint 2 |
|---|---|---|
| Escribir primero la prueba con los valores de la presentación de bases matemáticas | Unity tarda en abrir; esperar al editor frenaba el avance | Toda lógica nueva (MPR, ventaneo) va primero al núcleo con `dotnet test` |
| El fantoma sintético evitó depender de estudios reales | Las fechas de la Iteración 1 en el documento no coincidían con el trabajo real | Actualizar el documento al cerrar cada sprint, no al final |
| Los límites de WIP evitaron empezar historias sin terminar | La licencia de Unity para la CI no estaba lista | Configurar los secrets al inicio del Sprint 2 |

## 6. Release v0.1.0 (14 de diciembre de 2026)

- Merge de `dev` a `main` y etiqueta `v0.1.0`.
- La CI publica el build de Windows como artefacto cuando la licencia está configurada.
- Entregables: código fuente, este registro del sprint y el documento del proyecto.

## 7. Plan de los siguientes sprints

El semestre termina el 25 de diciembre de 2026, así que no se planifica nada en enero.

| Sprint | Fechas | Épicas | Historias | Puntos |
|---|---|---|---|---|
| 2 | 14 - 19 dic | E2 Visualización multiplanar, E3 Renderizado volumétrico, E4 Segmentación, E6 Verificación | HU-03, HU-04, HU-05, HU-06, HU-21, HU-09, HU-10 | 34 |
| 3 | 20 - 24 dic | E5 Realidad virtual, E6 Verificación y exportación, E3, E4 | Must: HU-07, HU-08, HU-11, HU-13. Should: HU-14, HU-15. Could: HU-19, HU-20 | 50 |

Release v0.2.0 el 19 de diciembre y release 1.0 el 24 de diciembre; el 23 es el último día de
desarrollo. Se prioriza Must; lo que no se termine queda en el backlog con su estado.
