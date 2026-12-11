using System;
using System.Linq;

namespace DicomVR.Cli
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var command = args.Length > 0 ? args[0] : string.Empty;
            var rest = args.Skip(1).ToArray();
            switch (command)
            {
                case "phantom":
                    return Phantom.Run(rest);
                case "nrrd":
                    return NrrdImport.Run(rest);
                case "inspect":
                    return Inspect.Run(rest);
                case "snapshot":
                    return Snapshot.Run(rest);
                default:
                    Console.WriteLine("Uso:");
                    Console.WriteLine("  dicomvr phantom [carpetaSalida] [tamano=256] [cortes=120]   genera un fantoma sintetico de torax");
                    Console.WriteLine("  dicomvr nrrd <archivo.nrrd> <carpetaSalida>                 convierte una tomografia publica a DICOM");
                    Console.WriteLine("  dicomvr inspect <carpetaDicom>                              carga la serie y muestra metadatos anonimos");
                    Console.WriteLine("  dicomvr snapshot <carpetaDicom> <salida.png> [corte] [preset]  guarda un corte axial en PNG (pulmon, tejido, hueso)");
                    return command.Length == 0 ? 0 : 1;
            }
        }
    }
}
