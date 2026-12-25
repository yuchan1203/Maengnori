using System;

namespace Maengnori.BalanceSim
{
    static class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            string mode = args.Length > 0 ? args[0] : "play";
            switch (mode)
            {
                case "play": return Playthrough.Run(args);
                case "calibrate": return Playthrough.Calibrate(args);
                case "tune": return Playthrough.Tune(args);
                case "trace": return Playthrough.Trace(args);
                case "layout": return Lab.Layouts();
                case "sample": return Playthrough.Sample(args);
                default:
                    Console.Error.WriteLine("모드: play | calibrate | tune | trace | layout | sample 폴더");
                    return 2;
            }
        }
    }
}
