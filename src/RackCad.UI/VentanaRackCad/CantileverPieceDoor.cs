using System;
using RackCad.Application.VentanaRackCad;
using RackCad.Application.Workspace;
using RackCad.UI.Editor;

namespace RackCad.UI.VentanaRackCad
{
    /// <summary>I-95 (G4): the window asks AutoCAD to insert ONE loose piece of a Cantilever; the plans are the ones of the draft when it was asked.</summary>
    public sealed record CantileverPieceInsertRequest(long RequestId, SessionId Session, CantileverComponentInsertionRequest Piece);

    /// <summary>What AutoCAD answered to the request of that number.</summary>
    public sealed record CantileverPieceInserted(long RequestId, bool Inserted, string Message);

    /// <summary>I-95 (G4): the door of «Insertar pieza suelta…» (RACKCANTILEVERPIEZA), with the rules of the other doors.</summary>
    public interface IRackCadCantileverPieceDoorPort : IRackCadRackDoorPort
    {
        RackCadClassicResult RequestCantileverPiece(CantileverPieceInsertRequest request);

        event Action<CantileverPieceInserted> CantileverPieceInserted;
    }

    /// <summary>The texts of that door; the command only calls them.</summary>
    public static class CantileverPieceDoorRules
    {
        public const string InsertCommand = "RACKCANTILEVERPIEZA";

        public const string OtherDrawingText =
            "La orden corrió en otro dibujo que el de la ventana: no se insertó nada. Vuelve a ese dibujo y pulsa «Insertar pieza suelta…» otra vez.";

        /// <summary>The answer of AutoCAD: <paramref name="failure"/> is why nothing was inserted, or null.</summary>
        public static CantileverPieceInserted Answer(CantileverPieceInsertRequest request, string failure) => failure != null
            ? new CantileverPieceInserted(request.RequestId, false, "No se insertó la pieza: " + failure.Trim().TrimEnd('.') + ". El dibujo no cambió.")
            : new CantileverPieceInserted(request.RequestId, true, "AutoCAD insertó la pieza suelta (" + request.Piece.Describe()
                + "). No es una línea: no sale en la lista ni se edita. Un «U» la deshace.");
    }
}
