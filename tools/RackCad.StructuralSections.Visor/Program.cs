using System;

namespace RackCad.StructuralSections.Visor
{
    /// <summary>Entry point of the visor. All the work is in <see cref="VisorCommand"/>, which the tests call with their own writers.</summary>
    public static class Program
    {
        public static int Main(string[] args) => VisorCommand.Run(args, Console.Out, Console.Error);
    }
}
