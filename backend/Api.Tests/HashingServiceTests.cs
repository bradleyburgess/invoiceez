using Api.Services;

namespace Api.Tests;

public class HashingServiceTests
{
    private readonly Sha256HashingService _service = new();

    [Fact]
    public void Hash_IsDeterministic()
    {
        Assert.Equal(_service.Hash("same-value"), _service.Hash("same-value"));
    }

    [Fact]
    public void Hash_WithDifferentInputs_ProducesDifferentValues()
    {
        Assert.NotEqual(_service.Hash("first-value"), _service.Hash("second-value"));
    }

    [Fact]
    public void Hash_MatchesKnownSha256Vector()
    {
        Assert.Equal(
            "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD",
            _service.Hash("abc")
        );
    }
}
