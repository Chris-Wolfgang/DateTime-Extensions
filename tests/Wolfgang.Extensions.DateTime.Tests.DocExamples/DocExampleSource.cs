using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using Xunit.Abstractions;

namespace Wolfgang.Extensions.DateTime.Tests.DocExamples;

/// <summary>
/// One extracted XML-doc &lt;example&gt;&lt;code&gt; block. Implements
/// <see cref="IXunitSerializable"/> so it can flow through
/// <c>[Theory]</c>/<c>[MemberData]</c> with a readable
/// <c>File:Line</c> display name per case.
/// </summary>
public sealed class DocExample : IXunitSerializable
{
    /// <summary>Absolute path of the source file the example came from.</summary>
    public string FilePath { get; private set; } = string.Empty;



    /// <summary>1-based line number of the first line of code inside &lt;code&gt;.</summary>
    public int FirstCodeLine { get; private set; }



    /// <summary>The de-commented, HTML-decoded C# snippet.</summary>
    public string Code { get; private set; } = string.Empty;



    /// <summary>Required by <see cref="IXunitSerializable"/> — do not remove.</summary>
    public DocExample()
    {
    }



    public DocExample(string filePath, int firstCodeLine, string code)
    {
        FilePath = filePath;
        FirstCodeLine = firstCodeLine;
        Code = code;
    }



    public void Deserialize(IXunitSerializationInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        FilePath = info.GetValue<string>(nameof(FilePath));
        FirstCodeLine = info.GetValue<int>(nameof(FirstCodeLine));
        Code = info.GetValue<string>(nameof(Code));
    }



    public void Serialize(IXunitSerializationInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        info.AddValue(nameof(FilePath), FilePath);
        info.AddValue(nameof(FirstCodeLine), FirstCodeLine);
        info.AddValue(nameof(Code), Code);
    }



    public override string ToString() => $"{Path.GetFileName(FilePath)}:{FirstCodeLine}";
}



/// <summary>
/// Locates the repository's src packages and extracts every XML-doc
/// &lt;example&gt;&lt;code&gt; block for compilation.
/// </summary>
public static class DocExampleSource
{
    private const string LibraryDirectoryName = "Wolfgang.Extensions.DateTime";
    private const string ExampleOpener = "/// <example>";
    private const string CodeOpener = "/// <code>";
    private const string CodeCloser = "/// </code>";
    private const string ExampleCloser = "/// </example>";

    /// <summary>
    /// Extracts every &lt;example&gt;&lt;code&gt; block from every .cs file in the
    /// library's src directory.
    /// </summary>
    public static IReadOnlyList<DocExample> ExtractAll()
    {
        // One src package here. The port this came from also walked a sibling Legacy
        // package; enumerating a directory that does not exist throws, so that loop is
        // gone rather than guarded - there is nothing for it to find.
        var mainDir = FindSrcDirectory();
        var examples = new List<DocExample>();

        // AllDirectories, not TopDirectoryOnly: the library is one file today, but a
        // subdirectory added later would silently stop being scanned, and examples in
        // it would rot unnoticed - precisely what this project exists to prevent.
        // bin/ and obj/ are skipped; they hold generated sources with no examples.
        foreach (var file in Directory.EnumerateFiles(mainDir, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(mainDir, file).Replace('\\', '/');
            if (relative.StartsWith("bin/", StringComparison.Ordinal)
                || relative.StartsWith("obj/", StringComparison.Ordinal))
            {
                continue;
            }

            examples.AddRange(ExtractFromFile(file));
        }

        return examples;
    }



    /// <summary>
    /// Counts the <c>&lt;example&gt;</c> openers in the same files
    /// <see cref="ExtractAll"/> scans, independently of the code-block
    /// extraction, so a test can assert that every example produced exactly one
    /// compiled snippet. An opener counts however the line is spaced
    /// (<c>///&lt;example&gt;</c> included), so a misspelled one cannot drop out of
    /// both counts at once.
    /// </summary>
    public static int CountExampleOpeners()
    {
        var mainDir = FindSrcDirectory();
        var count = 0;

        foreach (var file in Directory.EnumerateFiles(mainDir, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(mainDir, file).Replace('\\', '/');
            if (relative.StartsWith("bin/", StringComparison.Ordinal)
                || relative.StartsWith("obj/", StringComparison.Ordinal))
            {
                continue;
            }

            count += File.ReadLines(file).Count(line => HasTag(line.TrimStart(), "<example"));
        }

        return count;
    }



    /// <summary>
    /// Walks up from <see cref="AppContext.BaseDirectory"/> looking for
    /// <c>src/Wolfgang.Extensions.DateTime/</c>. Deliberately NOT
    /// <c>[CallerFilePath]</c> — that bakes in a build-machine path that
    /// resolves to a deterministic-build placeholder (e.g. <c>/_/...</c>)
    /// under CI, not a real filesystem path.
    /// </summary>
    private static string FindSrcDirectory() => FindSrcDirectory(AppContext.BaseDirectory);



    /// <summary>
    /// Starting-directory overload, split out purely so the not-found path
    /// is directly testable with a synthetic starting directory instead of
    /// depending on the real <see cref="AppContext.BaseDirectory"/> ever
    /// lacking a <c>src/</c> ancestor.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">
    /// No ancestor of <paramref name="startDirectory"/> contains
    /// <c>src/Wolfgang.Extensions.DateTime/</c>.
    /// </exception>
    internal static string FindSrcDirectory(string startDirectory)
    {
        var dir = new DirectoryInfo(startDirectory);

        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", LibraryDirectoryName);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException
        (
            $"Could not locate src/{LibraryDirectoryName}/ by walking up from '{startDirectory}'."
        );
    }



    /// <summary>
    /// Extracts the <c>&lt;example&gt;&lt;code&gt;</c> blocks of one file. Only the bare,
    /// one-tag-per-line form (<c>/// &lt;example&gt;</c>, one space after the slashes) is
    /// supported; any other spelling of the four tags throws rather than being skipped,
    /// because a skipped example is exactly the silent rot this project exists to catch.
    /// A tag is recognised wherever it appears on a <c>///</c> line, so
    /// <c>///&lt;example&gt;</c> and <c>///  &lt;code&gt;</c> are caught too.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// A line holds <c>&lt;example</c>, <c>&lt;code</c>, <c>&lt;/code</c> or
    /// <c>&lt;/example</c> in a form the extractor does not handle (other spacing,
    /// attributes, or another tag on the same line), or the file ends inside an example.
    /// </exception>
    internal static IEnumerable<DocExample> ExtractFromFile(string filePath)
    {
        var lines = File.ReadAllLines(filePath);
        var inExample = false;
        var inCode = false;
        var codeStartLine = -1;
        var codeLines = new List<string>();

        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].TrimStart();

            if (!inExample)
            {
                if (HasTag(trimmed, "<example"))
                {
                    RequireBareTag(trimmed, ExampleOpener, filePath, i + 1);
                    inExample = true;
                }

                continue;
            }

            if (!inCode)
            {
                if (HasTag(trimmed, "<code"))
                {
                    RequireBareTag(trimmed, CodeOpener, filePath, i + 1);
                    inCode = true;
                    codeStartLine = i + 2;  // 1-based line number of the line AFTER <code>
                    codeLines.Clear();
                }
                else if (HasTag(trimmed, "</example"))
                {
                    RequireBareTag(trimmed, ExampleCloser, filePath, i + 1);
                    inExample = false;
                }

                continue;
            }

            if (HasTag(trimmed, "</code"))
            {
                RequireBareTag(trimmed, CodeCloser, filePath, i + 1);
                inCode = false;
                yield return new DocExample(filePath, codeStartLine, DecodeSnippet(codeLines));
                continue;
            }

            codeLines.Add(StripDocCommentPrefix(trimmed));
        }

        if (inExample)
        {
            throw new InvalidOperationException
            (
                $"{filePath}: the file ends inside an <example>; its closing tag is missing or misspelled."
            );
        }
    }



    /// <summary>
    /// True when <paramref name="trimmedLine"/> is a <c>///</c> line that contains
    /// <paramref name="tag"/> (for example <c>&lt;code</c>) as a whole tag name, wherever
    /// it sits on the line and however the line is spaced. <c>&lt;codeBlock</c> does not
    /// match <c>&lt;code</c>.
    /// </summary>
    internal static bool HasTag(string trimmedLine, string tag)
    {
        if (!trimmedLine.StartsWith("///", StringComparison.Ordinal))
        {
            return false;
        }

        var at = trimmedLine.IndexOf(tag, StringComparison.Ordinal);
        if (at < 0)
        {
            return false;
        }

        var end = at + tag.Length;
        return end == trimmedLine.Length || !char.IsLetterOrDigit(trimmedLine[end]);
    }



    private static void RequireBareTag(string trimmedLine, string bareTag, string filePath, int lineNumber)
    {
        if (!string.Equals(trimmedLine, bareTag, StringComparison.Ordinal))
        {
            throw new InvalidOperationException
            (
                $"{filePath}:{lineNumber}: '{trimmedLine}' is not the bare '{bareTag}' this extractor handles; "
                + "put the tag on its own line with no attributes, or extend the extractor."
            );
        }
    }



    private static string StripDocCommentPrefix(string trimmedLine)
    {
        // trimmedLine starts with "///" — strip it plus at most one following space.
        var afterSlashes = trimmedLine[3..];
        return afterSlashes.StartsWith(' ') ? afterSlashes[1..] : afterSlashes;
    }



    private static string DecodeSnippet(IReadOnlyList<string> codeLines)
    {
        var builder = new StringBuilder();
        foreach (var line in codeLines)
        {
            builder.AppendLine(WebUtility.HtmlDecode(line));
        }

        return builder.ToString();
    }
}
