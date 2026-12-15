using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RackCad.Domain.Systems.Selective;

namespace RackCad.Application.Systems.Selective
{
    /// <summary>Qué tan grave es lo que la altura de una cabecera provoca en un fondo concreto.</summary>
    public enum SelectiveCabeceraHeightIssue
    {
        /// <summary>La cabecera queda por DEBAJO del nivel de carga superior: el larguero o la tarima sobresaldrían.</summary>
        Severe,

        /// <summary>Difiere del alto resuelto de ese poste: el frontal y el corte lateral pueden dejar de coincidir.</summary>
        Informative
    }

    /// <summary>Un hallazgo concreto: qué le pasa a esta altura en un fondo determinado.</summary>
    public sealed class SelectiveCabeceraHeightFinding
    {
        internal SelectiveCabeceraHeightFinding(int fondoIndex, SelectiveCabeceraHeightIssue issue, double reference)
        {
            FondoIndex = fondoIndex;
            Issue = issue;
            Reference = reference;
        }

        public int FondoIndex { get; }

        public SelectiveCabeceraHeightIssue Issue { get; }

        /// <summary>El valor contra el que se comparó: el nivel superior (severa) o el alto resuelto (informativa).</summary>
        public double Reference { get; }
    }

    /// <summary>
    /// Revisa la altura de una cabecera personalizada contra TODOS los fondos destino (I-43, gate 8.6E).
    /// <para>
    /// Una misma receta puede ser válida en un fondo, discrepante en otro y peligrosa en un tercero: cada fondo tiene
    /// su propia topología y sus propias alturas. Validar solo el fondo VISIBLE deja pasar en silencio justo el caso
    /// que el usuario no puede ver.
    /// </para>
    /// <para>
    /// Es una lectura PURA sobre el sistema ya resuelto: no decide cabeceras, no muta nada y no crea una autoridad
    /// nueva — consulta la que ya existe (<see cref="SelectiveDepthLayout.BaysOfFondo"/> y
    /// <see cref="SelectivePostGeometry"/>). Un destino que no tiene ese poste se OMITE: ni se crea, ni se recorta, ni
    /// bloquea a los demás.
    /// </para>
    /// </summary>
    public sealed class SelectiveCabeceraHeightReview
    {
        /// <summary>Pulgadas por debajo de las cuales dos alturas se consideran la misma. Criterio preexistente.</summary>
        private const double Tolerance = 0.5;

        /// <summary>Lugares que el aviso de un cambio nombra como máximo por regla; el resto se cuenta («y N más»).</summary>
        internal const int NoticePlaces = 6;

        private SelectiveCabeceraHeightReview(
            IReadOnlyList<SelectiveCabeceraHeightFinding> findings,
            IReadOnlyList<int> skippedFondos,
            int postIndex,
            double height)
        {
            Findings = findings;
            SkippedFondos = skippedFondos;
            PostIndex = postIndex;
            Height = height;
        }

        /// <summary>I-76: the severe rule alone, for who knows the top load level of a post and not its system (the page «Plantillas»).</summary>
        public static bool IsBelowTopLoad(double height, double topLoadLevel) => topLoadLevel > 0.0 && height < topLoadLevel - Tolerance;

        public IReadOnlyList<SelectiveCabeceraHeightFinding> Findings { get; }

        /// <summary>Fondos destino que NO tienen ese poste, por lo que no se revisaron.</summary>
        public IReadOnlyList<int> SkippedFondos { get; }

        public int PostIndex { get; }

        public double Height { get; }

        /// <summary>Hay al menos un fondo donde la cabecera queda por debajo del nivel de carga superior.</summary>
        public bool HasSevere => Findings.Any(f => f.Issue == SelectiveCabeceraHeightIssue.Severe);

        public bool HasInformative => Findings.Any(f => f.Issue == SelectiveCabeceraHeightIssue.Informative);

        public bool IsClean => Findings.Count == 0;

        /// <summary>
        /// Revisa <paramref name="height"/> en el poste <paramref name="postIndex"/> de cada fondo de
        /// <paramref name="targetFondos"/>. Los criterios numéricos son los que ya usaba el editor, aplicados ahora a
        /// cada destino en vez de solo al visible.
        /// </summary>
        public static SelectiveCabeceraHeightReview Of(
            SelectiveRackSystem system,
            IEnumerable<int> targetFondos,
            int postIndex,
            double height)
        {
            var findings = new List<SelectiveCabeceraHeightFinding>();
            var skipped = new List<int>();
            if (system == null || targetFondos == null)
            {
                return new SelectiveCabeceraHeightReview(findings, skipped, postIndex, height);
            }

            foreach (var k in targetFondos.Distinct().OrderBy(k => k))
            {
                var bays = SelectiveDepthLayout.BaysOfFondo(system, k);

                // Un fondo de C frentes tiene postes 0..C. Fuera de ese rango el poste no existe ALLI: se omite, que
                // es distinto de estar bien — el llamador lo reporta aparte.
                if (bays == null || bays.Count == 0 || postIndex < 0 || postIndex > bays.Count)
                {
                    skipped.Add(k);
                    continue;
                }

                var top = SelectivePostGeometry.TopLevelYAtPost(bays, postIndex);
                if (IsBelowTopLoad(height, top))
                {
                    findings.Add(new SelectiveCabeceraHeightFinding(k, SelectiveCabeceraHeightIssue.Severe, top));
                    continue; // una severa absorbe a la informativa del mismo fondo: es el mismo problema, peor
                }

                var resolved = SelectivePostGeometry.PostHeight(bays, postIndex, SelectivePostGeometry.FallbackHeight(bays, system.Height));
                if (resolved > 0.0 && Math.Abs(height - resolved) > Tolerance)
                {
                    findings.Add(new SelectiveCabeceraHeightFinding(k, SelectiveCabeceraHeightIssue.Informative, resolved));
                }
            }

            return new SelectiveCabeceraHeightReview(findings, skipped, postIndex, height);
        }

        /// <summary>
        /// UN solo mensaje para todos los fondos implicados: qué altura se pidió, dónde queda por debajo del nivel de
        /// carga y dónde solo difiere del alto resuelto. Abrir un diálogo por fondo convertiría una revisión en una
        /// ristra de avisos que nadie lee.
        /// </summary>
        public string Describe()
        {
            if (IsClean) return string.Empty;

            var text = "Altura de la cabecera del " + Post(PostIndex) + ": " + Inches(Height) + ".";

            var severe = Findings.Where(f => f.Issue == SelectiveCabeceraHeightIssue.Severe).ToList();
            if (severe.Count > 0)
            {
                text += "\n\nPor debajo del nivel de carga superior en: " + string.Join(", ", severe.Select(Where)) + "."
                    + "\nEl larguero o la tarima superiores sobresaldrían por encima del poste.";
            }

            var info = Findings.Where(f => f.Issue == SelectiveCabeceraHeightIssue.Informative).ToList();
            if (info.Count > 0)
            {
                text += "\n\nDifiere del alto resuelto en: " + string.Join(", ", info.Select(Where)) + "."
                    + "\nEl frontal coloca los largueros para el alto resuelto, así que el corte lateral y el frontal "
                    + "pueden dejar de coincidir.";
            }

            if (SkippedFondos.Count > 0)
            {
                text += "\n\nSin ese poste (se omiten): " + string.Join(", ", SkippedFondos.Select(One)) + ".";
            }

            return text;
        }

        /// <summary>
        /// La MISMA revisión para todas las cabeceras personalizadas efectivas de un sistema resuelto, en todos sus fondos y postes
        /// (I-74 Lote 03, Proposal V3 §8.3): cada una con su propia altura.
        /// </summary>
        public static IReadOnlyList<SelectiveCabeceraHeightDestinationFinding> OfSystem(SelectiveRackSystem system)
        {
            var findings = new List<SelectiveCabeceraHeightDestinationFinding>();
            for (var fondo = 0; system != null && fondo < SelectiveDepthLayout.Count(system); fondo++)
            {
                var fronts = SelectiveDepthLayout.BaysOfFondo(system, fondo)?.Count ?? 0;
                for (var post = 0; post <= fronts; post++) // un fondo de C frentes tiene postes 0..C
                {
                    var custom = SelectiveCabeceraAuthority.UsableCustomAt(system, fondo, post);
                    if (custom != null) findings.AddRange(OfDestinations(system, new[] { new SelectiveHeaderAddress(fondo, post) }, custom.Height));
                }
            }

            return findings;
        }

        /// <summary>Si el hallazgo de un mismo (fondo, poste) empeora: pasa a severo, o sigue severo y le falta más.</summary>
        internal static bool IsWorse(SelectiveCabeceraHeightDestinationFinding before, SelectiveCabeceraHeightDestinationFinding after)
            => after.Issue == SelectiveCabeceraHeightIssue.Severe
               && (before.Issue != SelectiveCabeceraHeightIssue.Severe
                   || after.Reference - after.Height > before.Reference - before.Height + Tolerance);

        /// <summary>El texto de los hallazgos que un cambio provoca, las severas primero y hasta <paramref name="maximum"/> lugares por regla.</summary>
        internal static string DescribeChanged(IReadOnlyList<SelectiveCabeceraHeightDestinationFinding> findings, int maximum)
        {
            string Group(SelectiveCabeceraHeightIssue issue, string title, string reference, string consequence)
            {
                var places = findings.Where(f => f.Issue == issue)
                    .Select(f => Place(f) + " (" + Inches(f.Height) + "; " + reference + Inches(f.Reference) + ")").ToList();
                if (places.Count == 0) return null;
                var more = places.Count > maximum ? " y " + (places.Count - maximum).ToString(CultureInfo.InvariantCulture) + " más" : string.Empty;
                return title + string.Join(", ", places.Take(maximum)) + more + ". " + consequence;
            }

            return string.Join(" ", new[]
            {
                Group(SelectiveCabeceraHeightIssue.Severe, "Cabeceras por debajo del nivel de carga superior: ", "nivel a ",
                    "El larguero o la tarima superiores sobresaldrían por encima del poste."),
                Group(SelectiveCabeceraHeightIssue.Informative, "Cabeceras que difieren del alto resuelto: ", "resuelto ",
                    "El corte lateral y el frontal pueden dejar de coincidir.")
            }.Where(text => text != null));
        }

        /// <summary>El lugar de un hallazgo: «F1, Poste 2».</summary>
        internal static string Place(SelectiveCabeceraHeightDestinationFinding finding)
            => One(finding.Address.FondoIndex) + ", " + Post(finding.Address.PostIndex);

        private static string Where(SelectiveCabeceraHeightFinding f) => One(f.FondoIndex) + " (" + Inches(f.Reference) + ")";

        /// <summary>Los FONDOS se numeran desde 1 y llevan la F del editor: F1, F2, F3.</summary>
        private static string One(int index) => "F" + (index + 1).ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// Los POSTES tambien se numeran desde 1, pero NO llevan la F: esa letra es de los fondos, y usarla para un
        /// poste hacia leer "poste F3" como si nombrara un fondo (I-43, gate 8.6H, R2-06).
        /// </summary>
        private static string Post(int index) => "Poste " + (index + 1).ToString(CultureInfo.InvariantCulture);

        private static string Inches(double value) => value.ToString("0.##", CultureInfo.InvariantCulture) + " in";

        /// <summary>
        /// La MISMA revisión para varias cabeceras destino a la vez (I-53, distribución por lotes): un hallazgo por
        /// (fondo, poste), en orden de fondo y poste.
        /// <para>
        /// No es una regla nueva ni una copia de los criterios: agrupa los destinos por poste y consulta <see cref="Of"/> con
        /// los fondos de cada uno. Un destino que ese sistema no tiene no produce hallazgo, igual que en <see cref="Of"/>;
        /// quien prepara el lote ya lo omitió e informó.
        /// </para>
        /// </summary>
        public static IReadOnlyList<SelectiveCabeceraHeightDestinationFinding> OfDestinations(
            SelectiveRackSystem system, IEnumerable<SelectiveHeaderAddress> destinations, double height)
        {
            var findings = new List<SelectiveCabeceraHeightDestinationFinding>();
            if (system == null || destinations == null)
            {
                return findings;
            }

            foreach (var post in destinations.GroupBy(destination => destination.PostIndex).OrderBy(group => group.Key))
            {
                var review = Of(system, post.Select(destination => destination.FondoIndex), post.Key, height);
                findings.AddRange(review.Findings.Select(finding => new SelectiveCabeceraHeightDestinationFinding(
                    new SelectiveHeaderAddress(finding.FondoIndex, post.Key), finding.Issue, finding.Reference, height)));
            }

            return findings.OrderBy(finding => finding.Address).ToList();
        }

        /// <summary>Una frase para UN destino, con la numeración del editor: F de fondo, Poste sin F.</summary>
        internal static string DescribeDestination(SelectiveCabeceraHeightDestinationFinding finding)
        {
            var where = Place(finding) + ": altura " + Inches(finding.Height);
            return finding.Issue == SelectiveCabeceraHeightIssue.Severe
                ? where + ", por debajo del nivel de carga superior (" + Inches(finding.Reference) + "). "
                  + "El larguero o la tarima superiores sobresaldrían por encima del poste."
                : where + ", difiere del alto resuelto (" + Inches(finding.Reference) + "). "
                  + "El corte lateral y el frontal pueden dejar de coincidir.";
        }
    }

    /// <summary>Un hallazgo de altura sobre UNA cabecera destino <c>(fondo, poste)</c> de una distribución por lotes (I-53).</summary>
    public sealed class SelectiveCabeceraHeightDestinationFinding
    {
        internal SelectiveCabeceraHeightDestinationFinding(
            SelectiveHeaderAddress address, SelectiveCabeceraHeightIssue issue, double reference, double height)
        {
            Address = address;
            Issue = issue;
            Reference = reference;
            Height = height;
        }

        public SelectiveHeaderAddress Address { get; }

        public SelectiveCabeceraHeightIssue Issue { get; }

        /// <summary>El valor contra el que se comparó: el nivel superior (severa) o el alto resuelto (informativa).</summary>
        public double Reference { get; }

        /// <summary>La altura de la receta, la misma en todos los destinos.</summary>
        public double Height { get; }

        public string Describe() => SelectiveCabeceraHeightReview.DescribeDestination(this);
    }
}
