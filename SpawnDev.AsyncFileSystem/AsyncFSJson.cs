using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace SpawnDev.AsyncFileSystem
{
    internal static class JsonOfAnyClass
    {
        internal const string Message = "The properties of the class are found by reflection, and a trimmed or ahead of time compiled application may not have them. Use the overload that takes a JsonTypeInfo<T>, from a JsonSerializerContext.";
    }

    /// <summary>JSON files in an application that is published trimmed, or compiled ahead of time: the description of the class comes from its <see cref="System.Text.Json.Serialization.JsonSerializerContext"/>.</summary>
    public static class AsyncFSJson
    {
        /// <summary>Writes <paramref name="data"/> to the file as JSON. The file is created if it does not exist, and replaced if it does.</summary>
        public static Task WriteJSON<T>(this IAsyncFS fs, string path, T data, JsonTypeInfo<T> typeInfo) => fs.Write(path, JsonSerializer.Serialize(data, typeInfo));

        /// <summary>Reads a JSON file.</summary>
        public static async Task<T> ReadJSON<T>(this IAsyncFS fs, string path, JsonTypeInfo<T> typeInfo) => JsonSerializer.Deserialize(await fs.ReadText(path).ConfigureAwait(false), typeInfo)!;
    }
}
