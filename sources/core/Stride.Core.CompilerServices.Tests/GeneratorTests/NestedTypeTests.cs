using Xunit;

namespace Stride.Core.CompilerServices.Tests.GeneratorTests;

public class NestedTypeTests : UnifiedGeneratorTestBase
{
    [Fact]
    public async Task ScansPublicNestedTypesButExcludesPrivateNestedTypes()
    {
        string testCode = """
            public class Outer
            {
                [global::Stride.Core.Reflection.AssemblyScan]
                public class PublicTarget {}
                public class PublicCandidate : PublicTarget {}
                [global::Stride.Core.Reflection.AssemblyScan]
                private class PrivateTarget {}
                private class PrivateCandidate : PublicTarget {}
            }
            """;

        await TestGeneration(testCode, ExpectedAssemblyScanCode("Outer.PublicTarget", ["Outer.PublicTarget", "Outer.PublicCandidate"]));
    }

    [Fact]
    public async Task ScansNestedGenericTypes()
    {
        string testCode = """
            public class Outer<T>
            {
                [global::Stride.Core.Reflection.AssemblyScan]
                public class Inner<U> {}
            }
            public class Candidate : Outer<int>.Inner<string> {}
            """;

        await TestGeneration(testCode, ExpectedAssemblyScanCode("Outer<>.Inner<>", ["Outer<>.Inner<>", "Candidate"]));
    }
}
