# ADR-0001: Arquitectura hexagonal ligera con slices verticales en un monorepo

- Estado: aceptada (Sprint 1)
- Fecha: 2026-11-30
- Participantes: Sara Quispe Choque, Kevin Paniagua

## Contexto

DicomVR es una aplicación Unity (C#) que carga tomografías DICOM, las muestra en
cortes 2D, en 3D por ray casting y en realidad virtual, y verifica trayectorias de
aguja. Restricciones:

- Equipo de dos personas, iteraciones de una semana (Scrumban).
- La materia evalúa las bases matemáticas (temas 3.1 a 3.11): deben poder
  probarse con valores calculados a mano.
- Unity tarda en abrir y compilar, y ejecutar pruebas dentro del editor es lento.
- Los datos de pacientes son sensibles.

La propuesta inicial fue "hexagonal en monorepo con vertical slice". Se evaluó
junto con dos alternativas.

| Opción | Ventaja | Problema en Unity |
|---|---|---|
| Todo en `Assets/Scripts` con MonoBehaviours | Rápido al inicio | La lógica queda atada al motor; no se prueba sin abrir Unity |
| Capas clásicas (UI, lógica, datos) | Conocida | Cada historia toca todas las capas; carpetas grandes por tipo técnico |
| **Hexagonal ligera + slices verticales** | Núcleo sin Unity, probado en segundos con `dotnet test`; cada historia vive en su carpeta | Requiere disciplina con las referencias (resuelto con asmdef y csproj) |

## Decisión

1. **Hexagonal ligera (puertos y adaptadores).** El dominio y los casos de uso
   son C# puro (`noEngineReferences: true`, .NET Standard 2.1, C# 9). Unity, el
   sistema de archivos y el formato DICOM son adaptadores que implementan
   puertos (interfaces) definidos por la aplicación.
2. **Pipeline de etapas en el núcleo.** El flujo de datos es una tubería y
   filtros (Buschmann et al., 1996): lectura DICOM → tensor HU → cortes →
   renderizado → segmentación → verificación de trayectorias → exportación
   JSON. Cada etapa recibe el resultado de la anterior y se prueba sola.
3. **Slices verticales dentro de la aplicación.** Cada historia o grupo de
   historias es una carpeta `Features/<Caso>` con su comando, su manejador y su
   resultado (`LoadSeries`, más adelante `Mpr`, `VolumeRendering`,
   `Measurement`, `TrajectoryPlanning`). Lo compartido vive en el dominio.
4. **Monorepo.** Un solo repositorio con el proyecto Unity, los proyectos .NET
   de pruebas, la documentación y la CI.
5. **Fuente única de código.** El núcleo es un paquete UPM embebido
   (`unity/Packages/com.umss.dicomvr.core`). Los `.csproj` de `dotnet/` enlazan
   esos mismos archivos `.cs`, de modo que el código se compila dos veces (Unity
   y .NET) sin copiarse.
6. **Reglas de dependencia verificadas por el compilador.** Cada ensamblado
   Unity (`.asmdef`) tiene su gemelo `.csproj` con las mismas referencias:

```
DicomVR.Core.Domain       (sin dependencias)
DicomVR.Core.Application  -> Domain
DicomVR.Core.Dicom        -> Domain, Application          (adaptador de archivos DICOM)
DicomVR.Unity             -> Domain, Application, Dicom, UnityEngine  (adaptadores del motor)
```

Si alguien usa `UnityEngine` en el dominio o el dominio llama al lector DICOM,
la compilación falla en ambos lados.

7. **Sin base de datos en la versión 1.0.** El sistema es de escritorio y
   monousuario; los planes quirúrgicos se guardan y exportan en JSON (RF-15).
   Un backend con API REST y PostgreSQL solo agrega superficie de ataque y
   trabajo sin cubrir una necesidad del alcance actual. Si se necesita
   compartir planes entre equipos, se agrega como adaptador de un puerto
   `IPlanRepository` sin tocar el dominio. Guardar el estudio procesado (HU-12),
   listar estudios y planes (HU-16) e iniciar sesión (HU-18) quedan como
   Won't (v1.0); el plan se exporta en JSON (HU-13), como pide la propuesta.
8. **Frontend y backend dentro de la misma aplicación.** El "frontend" es la
   capa Unity (`unity/Assets/DicomVR/`: paneles, vistas y controles VR) y el
   "backend" es el núcleo C# puro. Se comunican por llamadas en proceso a los
   casos de uso, no por red.

## Estructura

```
dicomvr/
├── unity/                                  proyecto Unity 6.3 LTS
│   ├── Packages/com.umss.dicomvr.core/     núcleo (C# puro)
│   │   ├── Runtime/Domain/                 vectores, matrices 4x4, geometría del volumen, HU
│   │   ├── Runtime/Application/Features/   slices verticales (LoadSeries, ...)
│   │   ├── Runtime/Dicom/                  adaptador: lector/escritor DICOM Part 10
│   │   └── Tests/Editor/                   pruebas NUnit (Unity Test Framework y dotnet)
│   └── Assets/DicomVR/                     adaptadores Unity: texturas, escena demo
├── dotnet/                                 csproj gemelos, pruebas y herramientas
├── docs/                                   ADR, sprints, BDD
└── .github/workflows/                      CI/CD
```

## Seguridad

- **Minimización de datos:** el lector DICOM solo extrae una lista blanca de
  etiquetas técnicas. Nombre, identificador y fecha de nacimiento del paciente
  nunca se leen a memoria. Los UID del estudio se seudonimizan con SHA-256.
- **Entrada no confiable:** los archivos DICOM se tratan como entrada hostil:
  límites de tamaño por archivo, por elemento y por volumen, verificación de
  límites en cada lectura y rechazo explícito de sintaxis de transferencia no
  soportadas. Hay pruebas con archivos truncados y longitudes falsas.
- **Repositorio:** `.gitignore` bloquea `*.dcm` y la carpeta `data/`; los datos de
  demostración son un fantoma sintético generado por código.
- **CI:** permisos mínimos (`contents: read`), secretos de Unity solo como
  *secrets* de GitHub, Dependabot para actualizar acciones.

## Consecuencias

- Las pruebas del núcleo corren en segundos con `dotnet test`, sin Unity ni
  licencia, en local y en GitHub Actions.
- Las mismas pruebas corren dentro de Unity (Test Runner, modo EditMode) y en la
  CI con GameCI cuando el repositorio tiene la licencia configurada.
- El código del núcleo se limita a C# 9 y .NET Standard 2.1 (lo que soporta
  Unity): sin `record`, sin `init`, sin namespaces de archivo.
- No se usa fo-dicom: su cadena de dependencias NuGet complica Unity. El lector
  propio cubre CT sin comprimir (Explicit e Implicit VR Little Endian), que es
  el caso de los estudios públicos de prueba, y deja la compresión como
  trabajo futuro.
