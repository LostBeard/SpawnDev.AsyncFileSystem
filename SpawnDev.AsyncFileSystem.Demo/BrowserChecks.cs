using SpawnDev.AsyncFileSystem.BrowserWASM;
using SpawnDev.SpawnJS;
using SpawnDev.SpawnJS.JSObjects;
using System.Text;
using System.Text.Json.Serialization;

namespace SpawnDev.AsyncFileSystem.Demo;

public record Note(string Title, int Stars, List<string> Tags);
[JsonSerializable(typeof(Note))]
partial class NoteContext : JsonSerializerContext { }

/// <summary>
/// Every function of the browser's file system once, in the app as it is published: trimmed. What the trimmer took away by mistake shows here, and not in a build.
/// The page says what came out, and window.asyncFSChecks holds it for a script.
/// </summary>
static class BrowserChecks
{
    const string Dir = "asyncfs-checks";

    public static async Task Run(IAsyncBrowserFileSystem fs)
    {
        var js = SpawnJSRuntime.Instance; int right = 0; var wrong = new List<string>(); var events = new List<string>(); fs.FileSystemChanged += (_, e) => events.Add($"{e.ChangeType} {e.Path}");
        async Task Check(string what, Func<Task<bool>> check) { try { if (await check()) { right++; return; } wrong.Add(what); } catch (Exception e) { wrong.Add($"{what}: {e.GetType().Name}: {e.Message}"); } }
        static string P(string name) => $"{Dir}/{name}";
        byte[] some = [1, 2, 3, 250], more = [9, 8]; var both = some.Concat(more).ToArray(); async Task<bool> Holds(string name, byte[] want) => (await fs.ReadBytes(P(name))).SequenceEqual(want);
        await fs.Remove(Dir, true);

        await Check("CreateDirectory, DirectoryExists", async () => { await fs.CreateDirectory(P("a/b")); return await fs.DirectoryExists(P("a/b")) && !await fs.FileExists(P("a/b")) && !await fs.DirectoryExists(P("a/c")); });
        await Check("bytes", async () => { await fs.Write(P("bytes"), some); await fs.Append(P("bytes"), more); return await Holds("bytes", both); });
        await Check("text", async () => { await fs.Write(P("text"), "Größe "); await fs.Append(P("text"), "drei"); return await fs.ReadText(P("text")) == "Größe drei" && await Holds("text", Encoding.UTF8.GetBytes("Größe drei")); });
        await Check("streams", async () => { await fs.Write(P("stream"), new MemoryStream(some)); await fs.Append(P("stream"), new MemoryStream(more)); await using var s = await fs.ReadStream(P("stream")); var got = new MemoryStream(); await s.CopyToAsync(got); return got.ToArray().SequenceEqual(both); });
        await Check("TypedArray", async () => { using var a = new Uint8Array(some); using var b = new Uint8Array(more); await fs.Write(P("typed"), a); await fs.Append(P("typed"), b); return await Holds("typed", both); });
        await Check("ArrayBuffer", async () => { using var a = new Uint8Array(some); using var b = a.Buffer; await fs.Write(P("buffer"), b); await fs.Append(P("buffer"), b); return await Holds("buffer", [.. some, .. some]); });
        await Check("DataView", async () => { using var a = new Uint8Array(some); using var b = a.Buffer; using var v = new DataView(b); await fs.Write(P("view"), v); await fs.Append(P("view"), v); return await Holds("view", [.. some, .. some]); });
        await Check("Blob", async () => { using var b = new Blob(new[] { some }); await fs.Write(P("blob"), b); await fs.Append(P("blob"), b); return await Holds("blob", [.. some, .. some]); });
        await Check("ReadTypedArray: Uint8Array", async () => { using var a = await fs.ReadTypedArray<Uint8Array>(P("bytes")); return a.ReadBytes().SequenceEqual(both); });
        await Check("ReadTypedArray: Uint16Array", async () => { using var a = await fs.ReadTypedArray<Uint16Array>(P("bytes")); return a.Length == 3; });
        await Check("ReadTypedArray: Float32Array", async () => { await fs.Write(P("float"), BitConverter.GetBytes(1.5f)); using var a = await fs.ReadTypedArray<Float32Array>(P("float")); return a.Length == 1; });
        await Check("ReadUint8Array, ReadArrayBuffer", async () => { using var a = await fs.ReadUint8Array(P("bytes")); using var b = await fs.ReadArrayBuffer(P("bytes")); return a.ReadBytes().SequenceEqual(both) && b.ByteLength == both.Length; });
        await Check("ReadFile, ReadBlobStream", async () => { using var f = await fs.ReadFile(P("bytes")); await using var s = await fs.ReadBlobStream(P("bytes")); return f.Size == both.Length && s.Length == both.Length; });
        var note = new Note("Größe \"3\"", 5, ["a", "b"]);
        await Check("JSON with a type info", async () => { await fs.WriteJSON(P("note.json"), note, NoteContext.Default.Note); var n = await fs.ReadJSON(P("note.json"), NoteContext.Default.Note); return n.Title == note.Title && n.Stars == 5 && n.Tags.SequenceEqual(note.Tags); });
        await Check("OpenStream, GetWriteStream, GetReadStream", async () => { await using (var w = await fs.GetWriteStream(P("open"), FileMode.Create)) await w.WriteAsync(some); await using var r = await fs.GetReadStream(P("open")); var got = new byte[r.Length]; await r.ReadExactlyAsync(got); return got.SequenceEqual(some); });
        await Check("handles", async () => { using var d = await fs.GetDirectoryHandle(Dir); using var f = await fs.GetFileHandle(P("bytes")); using var h = await fs.GetHandle(P("a")); return d!.Name == Dir && f!.Name == "bytes" && h!.Kind == "directory"; });
        await Check("GetInfo", async () => await fs.GetInfo(P("bytes")) is { IsDirectory: false, Size: 6 } && await fs.GetInfo(P("a")) is { IsDirectory: true } && await fs.GetInfo(P("none")) == null);
        await Check("lists", async () => (await fs.GetDirectories(Dir)).Count == 1 && (await fs.GetFiles(Dir)).Count == 10 && (await fs.GetEntries(Dir)).Count == 11 && (await fs.GetInfos(Dir, true)).Count == 12);
        await Check("EnumerateInfos", async () => { int n = 0; await foreach (var _ in fs.EnumerateInfos(Dir, true)) n++; return n == 12; });
        await Check("FileSystemChanged", () => Task.FromResult(events.Contains($"Changed {P("bytes")}") && events.Contains($"Changed {P("note.json")}")));
        await Check("a file that is not there", async () => { try { await fs.ReadBytes(P("none")); return false; } catch (FileNotFoundException) { return true; } });
        await Check("Remove", async () => { await fs.Remove(P("bytes")); await fs.Remove(Dir, true); return !await fs.Exists(Dir); });

        var said = $"{right} right, {wrong.Count} wrong{string.Concat(wrong.Select(w => "\n- " + w))}"; Console.WriteLine($"AsyncFS checks: {said}"); js.Set("asyncFSChecks", said);
    }
}
