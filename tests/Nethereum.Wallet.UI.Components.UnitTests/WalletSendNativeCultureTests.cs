using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Nethereum.Util;
using Nethereum.Wallet.UI.Components.SendTransaction;
using Nethereum.Wallet.UI.Components.SendTransaction.Models;
using Xunit;

namespace Nethereum.Wallet.UI.Components.UnitTests
{
    public class WalletSendNativeCultureTests
    {
        private const string Recipient = "0x1111111111111111111111111111111111111111";

        [Theory]
        [InlineData("en-US", "0.5")]
        [InlineData("es-ES", "0,5")]
        [InlineData("de-DE", "0,5")]
        public Task Given_AnAmountInTheUsersNumberFormat_When_ItIsSent_Then_TheRecipientReceivesThatAmount(string culture, string typed) =>
            WithCultureAsync(culture, async () =>
            {
                using var harness = await WalletDevChainHarness.CreateAsync();
                var viewModel = await OpenSendScreenAsync(harness);
                viewModel.NativeTransfer.Amount = typed;
                var half = UnitConversion.Convert.ToWei(0.5m);
                Assert.Equal(half, viewModel.NativeTransfer.GetTransferAmountInSmallestUnit());

                await viewModel.NextStepCommand.ExecuteAsync(null);
                Assert.True(viewModel.CanSendTransaction);
                await viewModel.SendTransactionCommand.ExecuteAsync(null);

                Assert.Equal(half, await WaitForBalanceAsync(harness));
            });

        [Theory]
        [InlineData("en-US", "0,5")]
        [InlineData("es-ES", "1.5")]
        [InlineData("de-DE", "1.5")]
        public Task Given_AGroupSeparatorInTheAmount_When_ItIsValidated_Then_TheFormRefusesIt(string culture, string typed) =>
            WithCultureAsync(culture, async () =>
            {
                using var harness = await WalletDevChainHarness.CreateAsync();
                var viewModel = await OpenSendScreenAsync(harness);
                viewModel.NativeTransfer.Amount = typed;

                Assert.False(viewModel.IsStep1Valid);
                Assert.False(viewModel.NativeTransfer.IsValid);
                Assert.True(viewModel.NativeTransfer.HasFieldErrors(nameof(TokenNativeTransferModel.Amount)));
                Assert.Equal(BigInteger.Zero, viewModel.Transaction.Transaction.GetAmountInWei());
            });

        [Theory]
        [InlineData("en-US")]
        [InlineData("es-ES")]
        [InlineData("de-DE")]
        public Task Given_TheMaximumAmount_When_ItIsSet_Then_FormAndTransactionReadTheSameValue(string culture) =>
            WithCultureAsync(culture, async () =>
            {
                using var harness = await WalletDevChainHarness.CreateAsync();
                var viewModel = await OpenSendScreenAsync(harness);
                var balance = BigInteger.Parse("1234567890123456789012");
                viewModel.NativeTransfer.AvailableBalance = balance;
                viewModel.NativeTransfer.SetMaxAmount();

                Assert.Equal(balance, viewModel.NativeTransfer.GetTransferAmountInSmallestUnit());
                Assert.Equal(balance, viewModel.Transaction.Transaction.GetAmountInWei());
            });

        private static async Task<SendNativeTokenViewModel> OpenSendScreenAsync(WalletDevChainHarness harness)
        {
            var viewModel = harness.Services.GetRequiredService<SendNativeTokenViewModel>();
            await viewModel.InitializeAsync();
            await viewModel.SelectTokenAsync(viewModel.AvailableTokens.Single(t => t.IsNative));
            viewModel.NativeTransfer.RecipientAddress = Recipient;
            return viewModel;
        }

        private static async Task<BigInteger> WaitForBalanceAsync(WalletDevChainHarness harness)
        {
            BigInteger balance = 0;
            for (var i = 0; i < 100 && balance == 0; i++)
            {
                balance = await harness.Node.GetBalanceAsync(Recipient);
                if (balance == 0) await Task.Delay(50);
            }
            return balance;
        }

        private static async Task WithCultureAsync(string name, Func<Task> test)
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(name, false);
                await test();
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }
}
