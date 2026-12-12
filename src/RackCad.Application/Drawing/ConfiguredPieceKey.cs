using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RackCad.Application.Drawing
{
    /// <summary>
    /// The identity of a dynamic piece once its parameters are set: its block and the value of every parameter. Two pieces with the same key
    /// have the same geometry in the space of the block, whatever their insertion, rotation and mirror are, so the second one can be a copy
    /// of the first one instead of a block that is configured again. Setting a parameter makes AutoCAD evaluate the whole dynamic block, and
    /// the racks of one drawing repeat the same few pieces: writing 46 racks configured 4628 pieces, two thirds of the time of the write.
    /// </summary>
    public static class ConfiguredPieceKey
    {
        /// <summary>The key of the piece; null when there is nothing to configure (no block or no parameters).</summary>
        public static string Of(HeaderBlockInstance instance)
        {
            if (instance == null || string.IsNullOrWhiteSpace(instance.BlockName) || instance.DynamicParameters.Count == 0) return null;

            // The drawer matches the parameters of the block without case (their authors write «longitud» or «LONGITUD») and the last one wins.
            var values = new Dictionary<string, double>(instance.DynamicParameters.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var pair in instance.DynamicParameters) values[pair.Key] = pair.Value;

            // Names are blocks and parameters of AutoCAD, which have no '|' in them. Only bitwise equal values share a key.
            var key = new StringBuilder(instance.BlockName.ToUpperInvariant());
            foreach (var pair in values.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
                key.Append('|').Append(pair.Key.ToUpperInvariant()).Append('=').Append(BitConverter.DoubleToInt64Bits(pair.Value));
            return key.ToString();
        }
    }
}
