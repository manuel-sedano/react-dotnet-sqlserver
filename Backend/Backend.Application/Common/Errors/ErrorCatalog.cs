namespace Backend.Application.Common.Errors;

/// <summary>
/// Centralized catalog of all domain error codes and their localized Spanish messages.
/// Error codes are organized by entity and operation type:
///   Alta (Create):       50x00 - 50x09
///   Baja (Delete):       50x10 - 50x19
///   Modificacion (Update): 50x20 - 50x29
/// </summary>
public static class ErrorCatalog
{
    public static readonly IReadOnlyDictionary<int, string> Messages =
        new Dictionary<int, string>
        {
            // ── pozo (50100 - 50199) ──────────────────────────────────────────────
            { 50100, "No se puede dar de alta el Pozo: datos inválidos." },
            { 50110, "No se puede dar de baja el Pozo: actualmente posee registros asociados." },
            { 50120, "No se puede modificar el Pozo: datos inválidos." },

            // ── pad (50200 - 50299) ───────────────────────────────────────────────
            { 50200, "No se puede dar de alta el Pad: datos inválidos." },
            { 50210, "No se puede dar de baja el Pad: actualmente posee registros asociados." },
            { 50220, "No se puede modificar el Pad: datos inválidos." },

            // ── tarea (50300 - 50399) ─────────────────────────────────────────────
            { 50300, "No se puede dar de alta la Tarea: datos inválidos." },
            { 50310, "No se puede dar de baja la Tarea: actualmente posee registros asociados a Modelo." },
            { 50320, "No se puede modificar la Tarea: datos inválidos." },

            // ── kpi (50400 - 50499) ───────────────────────────────────────────────
            { 50400, "No se puede dar de alta el Kpi: datos inválidos." },
            { 50410, "No se puede dar de baja el Kpi: actualmente posee registros asociados a Modelo." },
            { 50420, "No se puede modificar el Kpi: datos inválidos." },

            // ── tipo_pozo (50500 - 50599) ─────────────────────────────────────────
            { 50500, "No se puede dar de alta el Tipo de Pozo: datos inválidos." },
            { 50510, "No se puede dar de baja el Tipo de Pozo: actualmente posee registros asociados a Modelo." },
            { 50520, "No se puede modificar el Tipo de Pozo: datos inválidos." },

            // ── tipo_pad (50600 - 50699) ──────────────────────────────────────────
            { 50600, "No se puede dar de alta el Tipo de Pad: datos inválidos." },
            { 50610, "No se puede dar de baja el Tipo de Pad: actualmente posee registros asociados a Modelo." },
            { 50620, "No se puede modificar el Tipo de Pad: datos inválidos." },

            // ── etapa (50700 - 50799) ─────────────────────────────────────────────
            { 50700, "No se puede dar de alta la Etapa: datos inválidos." },
            { 50710, "No se puede dar de baja la Etapa: actualmente posee registros asociados a Tipo." },
            { 50711, "No se puede dar de baja la Etapa: actualmente posee registros asociados en Tarea." },
            { 50712, "No se puede dar de baja la Etapa: actualmente posee registros asociados en Kpi." },
            { 50720, "No se puede modificar la Etapa: datos inválidos." },

            // ── parametro (50800 - 50899) ─────────────────────────────────────────
            { 50800, "No se puede dar de alta el Parámetro: datos inválidos." },
            { 50810, "No se puede dar de baja el Parámetro: actualmente posee registros asociados a Estandar." },
            { 50811, "No se puede dar de baja el Parámetro: actualmente posee registros asociados a Modelo." },
            { 50820, "No se puede modificar el Parámetro: datos inválidos." },

            // ── modelo (50900 - 50999) ────────────────────────────────────────────
            { 50900, "No se puede dar de alta el Modelo: datos inválidos." },
            { 50910, "No se puede dar de baja el Modelo: actualmente posee registros asociados." },
            { 50920, "No se puede modificar el Modelo: datos inválidos." },

            // ── estandar (51000 - 51099) ──────────────────────────────────────────
            { 51000, "No se puede dar de alta el Estandar: datos inválidos." },
            { 51010, "No se puede dar de baja el Estandar: actualmente posee registros asociados." },
            { 51020, "No se puede modificar el Estandar: datos inválidos." },
        };

    /// <summary>
    /// Resolves the localized message for the given error code.
    /// Optionally formats it with the provided arguments using string.Format placeholders.
    /// Returns a generic fallback message if the code is not registered.
    /// </summary>
    public static string GetMessage(int code, params object[] args)
    {
        if (!Messages.TryGetValue(code, out var template))
            return "Ocurrió un error inesperado.";

        return args.Length > 0
            ? string.Format(template, args)
            : template;
    }
}
