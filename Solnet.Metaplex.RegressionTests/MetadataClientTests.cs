using Moq;
using Solnet.Metaplex.NFT;
using Solnet.Metaplex.NFT.Library;
using Solnet.Rpc;
using Solnet.Rpc.Core.Http;
using Solnet.Rpc.Messages;
using Solnet.Rpc.Models;
using Solnet.Wallet;
using Xunit;

namespace Solnet.Metaplex.RegressionTests;

public sealed class MetadataClientTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task MintInstructionUsesOwnerAndOptionalRuleset(bool create, bool withRuleset)
    {
        var owner = new Account();
        var mint = new Account();
        var ruleset = withRuleset ? new Account().PublicKey : null;
        var rpc = new Mock<IRpcClient>();
        rpc.SetReturnsDefault(Task.FromResult(new RequestResult<ulong> { Result = 1_000_000 }));
        rpc.SetReturnsDefault(Task.FromResult(new RequestResult<ResponseValue<LatestBlockHash>>
        {
            Result = new ResponseValue<LatestBlockHash>
            {
                Value = new LatestBlockHash { Blockhash = "11111111111111111111111111111111" }
            }
        }));
        rpc.SetReturnsDefault(Task.FromResult(new RequestResult<string> { Result = "signature" }));
        var client = new MetadataClient(rpc.Object);

        if (create)
        {
            var metadata = new Metadata
            {
                name = "Test",
                symbol = "TST",
                uri = "https://example.com/metadata.json",
                programmableConfig = ruleset == null ? null : new ProgrammableConfig(ruleset)
            };
            await client.CreateNFT(owner, mint, TokenStandard.ProgrammableNonFungible, metadata, true, true);
        }
        else
        {
            await client.Mint(owner, mint, true);
        }

        var send = Assert.Single(rpc.Invocations.Where(x => x.Method.Name == nameof(IRpcClient.SendTransactionAsync)));
        var bytes = Assert.IsType<byte[]>(send.Arguments[0]);
        var transaction = Transaction.Deserialize(bytes);
        var instruction = transaction.Instructions.Last();

        Assert.Equal(MetadataProgram.ProgramIdKey.KeyBytes, instruction.ProgramId);
        Assert.Equal(owner.PublicKey, instruction.Keys[1].PublicKey);
        Assert.Equal(ruleset ?? MetadataProgram.ProgramIdKey, instruction.Keys[13].PublicKey);
        Assert.Equal(withRuleset ? MetadataAuthProgram.ProgramIdKey : MetadataProgram.ProgramIdKey, instruction.Keys[14].PublicKey);
    }
}
