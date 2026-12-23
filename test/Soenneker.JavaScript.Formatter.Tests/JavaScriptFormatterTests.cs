using Soenneker.Utils.Directory.Abstract;
using Soenneker.Utils.File.Abstract;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Soenneker.JavaScript.Formatter.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.JavaScript.Formatter.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class JavaScriptFormatterTests : HostedUnitTest
{
    private readonly IFileUtil _fileUtil;

    private readonly IJavaScriptFormatter _util;

    public JavaScriptFormatterTests(Host host) : base(host)
    {
        _fileUtil = Resolve<IFileUtil>(true);
        _util = Resolve<IJavaScriptFormatter>(true);
    }

    [Test]
    public async Task Formatting_concurrently_keeps_outputs_separate()
    {
        await Parallel.ForAsync(0, 100, async (index, token) =>
        {
            string source = $"const value{index}={index};";
            string formatted = await _util.PrettyPrint(source, token);
            string normalized = await _util.Normalize(formatted, token);
            normalized.Should().Be($"const value{index}={index}");
        });
    }

    [Test]
    public async ValueTask PrettyPrint_should_format_script(CancellationToken cancellationToken)
    {
        const string source = "function test(){const value={a:1,b:2};if(value.a){return value.b+1;}return 0;}";

        string result = await _util.PrettyPrint(source, cancellationToken);

        result.Should().Contain(Environment.NewLine);
        result.Should().Contain("function test()");
        result.Should().Contain("    const value =");
        result.Should().Contain("        return value.b + 1;");
    }

    [Test]
    public async ValueTask Normalize_should_compact_script(CancellationToken cancellationToken)
    {
        const string source = """
                              function test() {
                                  const value = { a: 1, b: 2 };
                                  return value.a + value.b;
                              }
                              """;

        string result = await _util.Normalize(source, cancellationToken);

        result.Should().Be("function test(){const value={a:1,b:2};return value.a+value.b}");
    }

    [Test]
    public async ValueTask SavePrettyPrintedFile_should_write_destination_file(CancellationToken cancellationToken)
    {
        string directory = Path.Combine(Path.GetTempPath(), $"soenneker-js-formatter-{Guid.NewGuid():N}");
        await Resolve<IDirectoryUtil>(true).Create(directory, cancellationToken: cancellationToken);

        try
        {
            string sourcePath = Path.Combine(directory, "source.js");
            string destinationPath = Path.Combine(directory, "formatted.js");

            await _fileUtil.Write(sourcePath, "if(true){console.log('x')}", cancellationToken: cancellationToken);

            await _util.SavePrettyPrintedFile(sourcePath, destinationPath, log: false, cancellationToken);

            string result = await _fileUtil.Read(destinationPath, cancellationToken: cancellationToken);

            result.Should().Contain("if (true)");
            result.Should().Contain("console.log('x')");
        }
        finally
        {
            await Resolve<IDirectoryUtil>(true).Delete(directory);
        }
    }
}

