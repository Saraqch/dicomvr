# language: es
# Especificación viva de la épica E1. Cada escenario tiene una prueba automática NUnit con el
# mismo nombre en formato Given_When_Then (ver la columna "Prueba").

Característica: Gestión de estudios DICOM (E1)
  Como médico planificador
  quiero cargar una tomografía y conocer la posición real de cada vóxel
  para que mis mediciones y trayectorias estén en milímetros del paciente

  # HU-01 · RF-01 · Prueba: LoadSeriesTests.Given_SlicesInRandomFileOrder_When_Loading_Then_TheyAreSortedAlongTheSliceNormal
  Escenario: Los cortes se ordenan por posición y no por nombre de archivo
    Dado una carpeta con los cortes z = 5, z = -5 y z = 0 guardados en ese orden
    Cuando cargo la serie
    Entonces el tensor tiene los cortes en el orden z = -5, z = 0, z = 5

  # HU-01 · Prueba: LoadSeriesTests.Given_NonDicomFiles_When_Loading_Then_TheyAreSkippedWithAWarning
  Escenario: Archivos que no son DICOM se omiten con un aviso
    Dado una carpeta con dos cortes y un archivo "notes.txt"
    Cuando cargo la serie
    Entonces el volumen tiene 2 cortes
    Y se muestra un aviso que menciona "notes.txt"

  # HU-01 · Prueba: LoadSeriesTests.Given_IrregularSpacing_When_Loading_Then_TheStudyIsRejected
  Escenario: Una serie con cortes faltantes se rechaza
    Dado los cortes z = 0, z = 1 y z = 5
    Cuando cargo la serie
    Entonces la carga se rechaza porque la distancia entre cortes no es uniforme

  # HU-02 · RF-02 · RNF-04 · Prueba: VolumeGeometryTests.Given_AxialStudy_When_ConvertingVoxel_58_90_39_Then_PatientPointIs_65_Minus15_35
  Escenario: Conversión de vóxel a milímetros calculada a mano
    Dado un estudio con origen (-160, -160, -160) mm y vóxel de 2,5 × 2,5 × 5 mm
    Cuando convierto el vóxel i = 58, j = 90, k = 39
    Entonces obtengo el punto (65, -15, 35) mm con un error menor a 0,01 mm

  # HU-02 · Prueba: VolumeGeometryTests.Given_AxialStudy_When_ApplyingTheInverse_Then_TheOriginalVoxelIsRecovered
  Escenario: La matriz inversa devuelve el vóxel original
    Dado el mismo estudio
    Cuando convierto el punto (65, -15, 35) mm a vóxel
    Entonces obtengo i = 58, j = 90, k = 39

  # HU-17 · RF-03 · RNF-05 · Prueba: DicomPart10ReaderTests.Given_AFileWithPatientIdentity_When_Reading_Then_TheIdentityIsNotInTheResult
  Escenario: Los datos personales del paciente no llegan al sistema
    Dado un archivo DICOM con el nombre "PEREZ^JUAN", el identificador "CI-1234567" y la fecha de nacimiento 1980-01-01
    Cuando lo leo
    Entonces ninguno de esos datos aparece en el resultado

  # HU-17 · Prueba: StudyMetadataTests.Given_ALoadedSeries_When_ReadingMetadata_Then_OnlyTechnicalDataAndAPseudonymAreExposed
  Escenario: El estudio se identifica con un seudónimo
    Dado una serie cargada
    Cuando consulto sus metadatos
    Entonces veo un código "EST-" seguido de 10 dígitos hexadecimales, la modalidad, el año y el tamaño del vóxel
    Y no veo el UID original del estudio

  # Seguridad · Prueba: DicomPart10ReaderTests.Given_CorruptedBytes_When_Reading_Then_OnlyInvalidStudyExceptionIsEverThrown
  Escenario: Archivos corruptos no detienen la aplicación
    Dado 300 archivos DICOM con bytes alterados al azar
    Cuando los leo
    Entonces cada archivo se acepta o se rechaza con un mensaje, sin errores inesperados
