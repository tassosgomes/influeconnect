using AwesomeAssertions;
using InflueConnect.Creators.Domain.Validation;
using Xunit;

namespace InflueConnect.UnitTests.Creators.Validation;

[Trait("Unit", "Creators - Contact free text")]
public sealed class ContactFreeTextTest
{
    [Theory(DisplayName = nameof(FindsContactExactlyAsWritten))]
    [InlineData("Escreva para bia@email.example!", "bia@email.example")]
    [InlineData("Contato (bia.souza+prod@domínio.com.br).", "bia.souza+prod@domínio.com.br")]
    [InlineData("Acesse (http://exemplo.xyz/card).", "http://exemplo.xyz/card")]
    [InlineData("Veja HTTPS://exemplo.xyz/card?a=1.", "HTTPS://exemplo.xyz/card?a=1")]
    [InlineData("Veja WWW.exemplo.xyz!", "WWW.exemplo.xyz")]
    [InlineData("Ela escreve no meu.site/novidades.", "meu.site/novidades")]
    [InlineData("Ligue no 2133334321.", "2133334321")]
    [InlineData("Ligue no (21) 3333-4321.", "(21) 3333-4321")]
    [InlineData("Ligue no 21 90000-0000.", "21 90000-0000")]
    [InlineData("Ligue no +55 (21) 90000-0000.", "+55 (21) 90000-0000")]
    [InlineData("Ligue no +5521900000000.", "+5521900000000")]
    [InlineData("Ligue no 21.90000.0000.", "21.90000.0000")]
    [InlineData("Ligue no 900000000.", "900000000")]
    [InlineData("Ligue no 90000 0000.", "90000 0000")]
    public void FindsContactExactlyAsWritten(string text, string excerpt)
        => ContactFreeText.FindContact(text).Should().Be(excerpt);

    [Theory(DisplayName = nameof(RecognizesEachApprovedTopLevelDomain))]
    [InlineData("com")]
    [InlineData("br")]
    [InlineData("net")]
    [InlineData("org")]
    [InlineData("me")]
    [InlineData("link")]
    [InlineData("bio")]
    [InlineData("app")]
    [InlineData("io")]
    [InlineData("site")]
    [InlineData("online")]
    [InlineData("shop")]
    [InlineData("store")]
    public void RecognizesEachApprovedTopLevelDomain(string suffix)
    {
        var site = $"portfolio.{suffix}";
        ContactFreeText.FindContact($"Veja {site}.").Should().Be(site);
    }

    [Theory(DisplayName = nameof(AllowsTextThatDoesNotContainContactInformation))]
    [InlineData("@perfil")]
    [InlineData("Um orçamento de R$ 1.500.")]
    [InlineData("O intervalo de 2024-2025.")]
    [InlineData("Já são 10.000 seguidores.")]
    [InlineData("De 09:00 às 18:30.")]
    [InlineData("Trabalho ao meio-dia.")]
    [InlineData("Um projeto chamado portfolio.xyz.")]
    [InlineData("Um título exemplo.comercial ou exemplo.com.invalid.")]
    [InlineData("O nome @perfil.bio.")]
    [InlineData("O número local 812345678.")]
    public void AllowsTextThatDoesNotContainContactInformation(string text)
        => ContactFreeText.FindContact(text).Should().BeNull();
}
