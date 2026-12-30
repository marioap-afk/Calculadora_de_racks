using System;

namespace RackCad.Application.VentanaRackCad
{
    /// <summary>
    /// I-95 (G5): the door of a click in the drawing. Selecting a block of a rack opens its editor in the window, so its read cannot be a command:
    /// a command clears the selection the user just made. The door runs the read of the window at the next rest of the drawing, without a command;
    /// it only reads (<see cref="RackCadShortcutRules.InlineReads"/>), and changes neither the drawing nor the selection.
    /// </summary>
    public interface IRackCadClickPort
    {
        /// <summary>
        /// Runs <paramref name="ask"/> (the window asks this door for ONE read, as «Editar aquí» does) and, when it asked, runs that read at the
        /// next rest of the drawing and then calls <paramref name="answered"/>.
        /// </summary>
        void ReadWithoutCommand(Action ask, Action answered);
    }
}
