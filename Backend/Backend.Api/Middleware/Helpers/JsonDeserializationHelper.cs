using System.Text.Json;

namespace Backend.Api.Middleware.Helpers;

/// <summary>
/// Helper para deserialización segura de respuestas JSON.
/// Proporciona métodos para deserializar body de respuestas con manejo robusto de excepciones.
/// </summary>
internal sealed class JsonDeserializationHelper
{
    private JsonDeserializationHelper() { }
    /// <summary>
    /// Opciones de JsonSerializer configuradas para el middleware.
    /// Usa CamelCase naming policy y ignora valores nulos al escribir.
    /// </summary>
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    /// <summary>
    /// Deserializa un string JSON a un JsonElement.
    /// </summary>
    /// <param name="json">String JSON a deserializar.</param>
    /// <returns>JsonElement si la deserialización es exitosa; null si el JSON es inválido o vacío.</returns>
    internal static JsonElement? TryDeserializeToJsonElement(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow
            });
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Serializa un objeto a string JSON usando las opciones por defecto del middleware.
    /// </summary>
    /// <typeparam name="T">Tipo del objeto a serializar.</typeparam>
    /// <param name="obj">Objeto a serializar.</param>
    /// <returns>String JSON serializado.</returns>
    internal static string SerializeToJson<T>(T obj)
    {
        return JsonSerializer.Serialize(obj, DefaultOptions);
    }

    /// <summary>
    /// Obtiene las opciones de JsonSerializer configuradas para el middleware.
    /// </summary>
    /// <returns>JsonSerializerOptions configuradas.</returns>
    internal static JsonSerializerOptions GetDefaultOptions()
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false
        };
    }
}
