using System.Threading;
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.Hex.HexTypes;
using Nethereum.XUnitEthereumClients;
using Xunit; 
 // ReSharper disable ConsiderUsingConfigureAwait  
 // ReSharper disable AsyncConverter.ConfigureAwaitHighlighting

namespace Nethereum.Contracts.IntegrationTests.EncodingInputOutput
{
    [Collection(EthereumClientIntegrationFixture.ETHEREUM_CLIENT_COLLECTION_DEFAULT)]
    public class SmartContractSha3Hashes
    {
        private readonly EthereumClientIntegrationFixture _ethereumClientIntegrationFixture;

        public SmartContractSha3Hashes(EthereumClientIntegrationFixture ethereumClientIntegrationFixture)
        {
            _ethereumClientIntegrationFixture = ethereumClientIntegrationFixture;
        }

        [Fact]
        public async void Test()
        {
            /* 
             contract Hashes{
                
                function sha3Test(string _myvalue) returns (bytes32 val){
                    return sha3(_myvalue);
                }
    
                bytes32 public myHash;
    
                function storeMyHash(bytes32 _myHash){
                    myHash = _myHash;    
                }
            }
            */

            var text = "code monkeys are great";
            var hash = "0x1c21348936d43dc62d853ff6238cff94e361f8dcee9fde6fd5fbfed9ff663150";

            var web3 = _ethereumClientIntegrationFixture.GetWeb3();
            var senderAddress = EthereumClientIntegrationFixture.AccountAddress;

            var sha3Hello = Web3.Web3.Sha3(text);
            Assert.Equal(hash, "0x" + sha3Hello);

            var contractByteCode =
                "0x6060604052610154806100126000396000f360606040526000357c0100000000000000000000000000000000000000000000000000000000900480632bb49eb71461004f5780637c886096146100bd578063b6f61649146100d55761004d565b005b6100a36004808035906020019082018035906020019191908080601f0160208091040260200160405190810160405280939291908181526020018383808284378201915050505050509090919050506100fc565b604051808260001916815260200191505060405180910390f35b6100d3600480803590602001909190505061013d565b005b6100e2600480505061014b565b604051808260001916815260200191505060405180910390f35b600081604051808280519060200190808383829060006004602084601f0104600f02600301f15090500191505060405180910390209050610138565b919050565b806000600050819055505b50565b6000600050548156";

            var abi =
                @"[{""constant"":false,""inputs"":[{""name"":""_myvalue"",""type"":""string""}],""name"":""sha3Test"",""outputs"":[{""name"":""val"",""type"":""bytes32""}],""type"":""function""},{""constant"":false,""inputs"":[{""name"":""_myHash"",""type"":""bytes32""}],""name"":""storeMyHash"",""outputs"":[],""type"":""function""},{""constant"":true,""inputs"":[],""name"":""myHash"",""outputs"":[{""name"":"""",""type"":""bytes32""}],""type"":""function""}]";

            var receipt = await web3.Eth.DeployContract.SendRequestAndWaitForReceiptAsync(contractByteCode,
                senderAddress, new HexBigInteger(900000), null, null, default(CancellationToken)).ConfigureAwait(false);

            //"0x350b79547251fdb18b64ec17cf3783e7d854bd30" (prev deployed contract)

            var contract = web3.Eth.GetContract(abi, receipt.ContractAddress);

            var sha3Function = contract.GetFunction("sha3Test");
            var result = await sha3Function.CallAsync<byte[]>(text).ConfigureAwait(false);
            Assert.Equal(hash, "0x" + result.ToHex());

            var storeMyHash = contract.GetFunction("storeMyHash");
            var gas = await storeMyHash.EstimateGasAsync(senderAddress, null, null, hash.HexToByteArray()).ConfigureAwait(false);
            var receiptTxn =
                await storeMyHash.SendTransactionAndWaitForReceiptAsync(senderAddress, gas, null, default(CancellationToken),
                    hash.HexToByteArray()).ConfigureAwait(false);

            var myHashFuction = contract.GetFunction("myHash");
            result = await myHashFuction.CallAsync<byte[]>().ConfigureAwait(false);
            Assert.Equal(hash, "0x" + result.ToHex());
        }
    }
}