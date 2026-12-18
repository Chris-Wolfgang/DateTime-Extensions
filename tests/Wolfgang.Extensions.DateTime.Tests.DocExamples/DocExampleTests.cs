using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Wolfgang.Extensions.DateTime.Tests.DocExamples;

/// <summary>
/// Compiles every XML-doc &lt;example&gt;&lt;code&gt; block in the library's public
/// API against the real assembly, so a renamed/removed member the docs
/// still reference fails the build instead of drifting silently (#233).
/// </summary>
/// <remarks>
/// Each snippet is compiled inside an empty context class, with only <c>System</c>,
/// <c>System.Globalization</c>, <c>System.Threading.Tasks</c> and the library namespace in
/// scope, so an example must be self-contained to pass.
/// </remarks>
public sealed class DocExampleTests
{
    private static readonly IReadOnlyList<DocExample> Examples = DocExampleSource.ExtractAll();



    public static IEnumerable<object[]> ExampleCases() => Examples.Select(example => new object[] { example });



    [Theory]
    [MemberData(nameof(ExampleCases))]
    public void Example_compiles(DocExample example)
    {
        ArgumentNullException.ThrowIfNull(example);

        var errors = DocExampleCompiler.Compile(example);

        Assert.True
        (
            errors.Count == 0,
            $"{example} failed to compile:{Environment.NewLine}" +
            string.Join(Environment.NewLine, errors)
        );
    }



    [Fact]
    public void Example_compiles_when_code_contains_yield_uses_iterator_signature()
    {
        // Exercises BuildWrapperSource's "yield" branch directly. This library is
        // synchronous DateTime arithmetic, so no real example is an iterator and the
        // branch is unreachable through the Theory above.
        var example = new DocExample("synthetic.cs", 1, "yield return \"ok\";");

        var errors = DocExampleCompiler.Compile(example);

        Assert.Empty(errors);
    }



    [Fact]
    public void Example_compiles_when_code_has_no_await_or_yield_uses_sync_void_signature()
    {
        // The synchronous branch every real example here takes. Kept as a direct
        // test so a change to the branch order is caught by name rather than by a
        // confusing failure in the Theory above.
        var example = new DocExample("synthetic.cs", 1, "var x = 1 + 1;");

        var errors = DocExampleCompiler.Compile(example);

        Assert.Empty(errors);
    }



    [Fact]
    public void FindSrcDirectory_when_no_ancestor_has_a_src_directory_throws_DirectoryNotFoundException()
    {
        // A fresh temp subdirectory has no src/Wolfgang.Extensions.DateTime/
        // anywhere in its ancestor chain, unlike AppContext.BaseDirectory in every
        // real test run — this is the only way to reach the not-found path.
        var isolatedStart = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        var ex = Assert.Throws<DirectoryNotFoundException>
        (
            () => DocExampleSource.FindSrcDirectory(isolatedStart)
        );

        Assert.Contains(isolatedStart, ex.Message, StringComparison.Ordinal);
    }



    [Fact]
    public void ExtractAll_when_examples_exist_finds_at_least_the_known_count()
    {
        // Floor guard: if the extractor's <example>/<code> line-matching
        // ever breaks (e.g. a doc-comment format change it doesn't
        // handle), this fails LOUD instead of the Theory above silently
        // running zero cases and reporting a vacuous pass.
        Assert.True
        (
            Examples.Count >= 14,
            $"Expected at least 14 <example> blocks, found {Examples.Count}. " +
            "If this is a real removal, lower the floor deliberately — don't just delete this test."
        );
    }



    [Fact]
    public void ExtractAll_extracts_exactly_one_snippet_per_example_opener()
    {
        // The floor above catches a total breakage; this catches a partial one - an
        // example whose <code> the extractor did not recognise and skipped.
        Assert.Equal
        (
            DocExampleSource.CountExampleOpeners(),
            Examples.Count
        );
    }



    [Theory]
    [InlineData("/// <code language=\"csharp\">")]
    [InlineData("/// <code> var x = 1;")]
    public async Task ExtractFromFile_when_code_tag_has_attributes_or_trailing_text_throws(string codeLine)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".cs");
        var source = string.Join
        (
            Environment.NewLine,
            "/// <example>",
            codeLine,
            "/// var x = 1;",
            "/// </code>",
            "/// </example>"
        );

        try
        {
            await File.WriteAllTextAsync(path, source);

            var exception = Assert.Throws<InvalidOperationException>
            (
                () => DocExampleSource.ExtractFromFile(path).ToList()
            );

            Assert.Contains(":2:", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }



    [Fact]
    public async Task ExtractFromFile_when_example_and_code_share_a_line_throws()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".cs");
        var source = string.Join
        (
            Environment.NewLine,
            "/// <example><code>",
            "/// var x = 1;",
            "/// </code></example>"
        );

        try
        {
            await File.WriteAllTextAsync(path, source);

            var exception = Assert.Throws<InvalidOperationException>
            (
                () => DocExampleSource.ExtractFromFile(path).ToList()
            );

            Assert.Contains(":1:", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }



    [Theory]
    [InlineData(1, "///<example>")]
    [InlineData(1, "///  <example>")]
    [InlineData(2, "///<code>")]
    [InlineData(4, "///</code>")]
    [InlineData(5, "///</example>")]
    public async Task ExtractFromFile_when_a_tag_is_spaced_differently_throws_instead_of_skipping_the_example
    (
        int lineNumber,
        string misspelledLine
    )
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".cs");
        var lines = new[] { "/// <example>", "/// <code>", "/// var x = 1;", "/// </code>", "/// </example>" };
        lines[lineNumber - 1] = misspelledLine;

        try
        {
            await File.WriteAllTextAsync(path, string.Join(Environment.NewLine, lines));

            var exception = Assert.Throws<InvalidOperationException>
            (
                () => DocExampleSource.ExtractFromFile(path).ToList()
            );

            Assert.Contains($":{lineNumber}:", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }



    [Fact]
    public async Task ExtractFromFile_skips_prose_before_the_code_and_keeps_blank_code_lines()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".cs");
        var source = string.Join
        (
            Environment.NewLine,
            "/// <example>",
            "/// Prose before the code block is not part of the snippet.",
            "/// <code>",
            "/// var x = 1;",
            "///",
            "/// </code>",
            "/// </example>"
        );

        try
        {
            await File.WriteAllTextAsync(path, source);

            var example = Assert.Single(DocExampleSource.ExtractFromFile(path));

            Assert.Equal
            (
                "var x = 1;" + Environment.NewLine + Environment.NewLine,
                example.Code
            );
        }
        finally
        {
            File.Delete(path);
        }
    }



    [Fact]
    public async Task ExtractFromFile_when_the_file_ends_inside_an_example_throws()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".cs");
        var source = string.Join
        (
            Environment.NewLine,
            "/// <example>",
            "/// <code>",
            "/// var x = 1;"
        );

        try
        {
            await File.WriteAllTextAsync(path, source);

            var exception = Assert.Throws<InvalidOperationException>
            (
                () => DocExampleSource.ExtractFromFile(path).ToList()
            );

            Assert.Contains("ends inside an <example>", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }



    [Theory]
    [InlineData("/// <code>", true)]
    [InlineData("///<code", true)]
    [InlineData("/// <codeBlock>", false)]
    [InlineData("/// plain prose", false)]
    [InlineData("// <code>", false)]
    public void HasTag_matches_a_whole_tag_name_on_a_doc_comment_line_however_it_is_spaced
    (
        string trimmedLine,
        bool expected
    )
    {
        ArgumentNullException.ThrowIfNull(trimmedLine);

        Assert.Equal(expected, DocExampleSource.HasTag(trimmedLine, "<code"));
    }



    [Fact]
    public void Example_compiles_when_code_contains_await_uses_async_task_signature()
    {
        // Exercises BuildWrapperSource's "await" branch. Nothing in this library is
        // asynchronous, so no real example reaches it - but the branch exists and an
        // untested branch in the harness is a harness nobody can trust.
        var example = new DocExample("synthetic.cs", 1, "await Task.Yield();");

        var errors = DocExampleCompiler.Compile(example);

        Assert.Empty(errors);
    }



    [Fact]
    public void Compile_when_the_snippet_does_not_compile_reports_the_errors()
    {
        // The property that makes this whole project worth having: it must be able to
        // FAIL. A detector that only ever passes is indistinguishable from one that
        // checks nothing, which is exactly what this project would have been before
        // the library had any <example> blocks at all.
        var example = new DocExample("synthetic.cs", 1, "var x = NoSuchMethodExists();");

        var errors = DocExampleCompiler.Compile(example);

        Assert.NotEmpty(errors);
        Assert.Contains
        (
            errors,
            error => error.ToString().Contains("NoSuchMethodExists", StringComparison.Ordinal)
        );
    }



    [Fact]
    public void Compile_when_yield_appears_only_in_a_comment_uses_the_synchronous_signature()
    {
        // Regression guard for substring classification. Deciding the wrapper signature
        // by searching the raw text gave this snippet an IEnumerable<string> signature it
        // cannot satisfy - no yield statement, so "not all code paths return a value" -
        // and the example failed for a reason unrelated to the example. Classifying by
        // syntax sees no YieldStatementSyntax and picks the synchronous branch.
        var example = new DocExample("synthetic.cs", 1, "var x = 1; // yield and await, in a comment");

        var errors = DocExampleCompiler.Compile(example);

        Assert.Empty(errors);
    }
}
