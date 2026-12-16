namespace RackCad.Application.ProjectVariables
{
    /// <summary>
    /// How a reason names the rack it is about (smoke of I-74 Lote 04, OV-07 and OV-08): by its name, the one the user sees in the drawing
    /// and in the window, and by its identity only when it has no name. The identity was written before the name, and a user cannot act on it.
    /// </summary>
    public static class RackReasonText
    {
        /// <summary>«El rack «C»», or «El rack 2621a31a-…» when the rack has no name.</summary>
        public static string Subject(string rackId, string rackName)
            => string.IsNullOrWhiteSpace(rackName) ? "El rack " + rackId : "El rack «" + rackName.Trim() + "»";
    }
}
