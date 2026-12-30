using Property.Core.Entities;
using Property.Core.Enums;
using Property.Core.Exceptions;

namespace Property.Tests;

/// <summary>The cadastre check rules on the property, without HTTP.</summary>
public sealed class CadastreCheckTests
{
    private static readonly DateTimeOffset Now = PropertyTestData.Now;
    private static readonly Guid BrokerId = PropertyTestData.BrokerId;

    [Fact]
    public void OwnerIsTheSeller_IsVerifiedAtOnce()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);

        property.RecordCadastreCheck(BrokerId, Matching(), Now);

        var check = Assert.IsType<CadastreCheck>(property.CadastreCheck);
        Assert.Equal("Petar Petrović", check.OwnerName);
        Assert.Equal("Hipoteka Banka Intesa", check.Encumbrances);
        Assert.True(check.IsRegisteredInCadastre);
        Assert.Equal(Now, check.CheckedAt);
        Assert.True(property.IsCadastreVerified);
    }

    [Fact]
    public void OwnerIsNotTheSeller_NeedsTheNote_AndIsVerifiedOnlyWithTheDocument()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);

        var error = Assert.Throws<BusinessRuleViolationException>(() =>
            property.RecordCadastreCheck(BrokerId, NotMatching(powerOfAttorneyNote: " "), Now));
        Assert.Contains("PowerOfAttorneyNote", error.Errors.Keys);

        property.RecordCadastreCheck(BrokerId, NotMatching(), Now);
        Assert.False(property.IsCadastreVerified);

        property.AttachPowerOfAttorney(BrokerId, DocumentFileType.Pdf, 2048, Now);
        Assert.True(property.IsCadastreVerified);
        Assert.Equal($"{property.Id}/power-of-attorney.pdf", property.PowerOfAttorneyKey);
    }

    [Fact]
    public void MissingOrTooLongOwnerName_IsRejected()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);

        var empty = Assert.Throws<BusinessRuleViolationException>(() =>
            property.RecordCadastreCheck(BrokerId, Matching(ownerName: ""), Now));
        var tooLong = Assert.Throws<BusinessRuleViolationException>(() =>
            property.RecordCadastreCheck(BrokerId, Matching(ownerName: new string('a', 201)), Now));

        Assert.Contains("OwnerName", empty.Errors.Keys);
        Assert.Contains("OwnerName", tooLong.Errors.Keys);
        Assert.Null(property.CadastreCheck);
    }

    [Theory]
    [InlineData(PropertyStatus.Draft)]
    [InlineData(PropertyStatus.OpenForBrokers)]
    [InlineData(PropertyStatus.Listed)]
    [InlineData(PropertyStatus.Sold)]
    public void OnlyWhileRepresented(PropertyStatus status)
    {
        var property = PropertyFactory.InStatus(status);

        Assert.Throws<PropertyStatusConflictException>(() => property.RecordCadastreCheck(BrokerId, Matching(), Now));
    }

    [Fact]
    public void OnlyTheRepresentingBroker()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);

        Assert.Throws<PropertyStatusConflictException>(() => property.RecordCadastreCheck(Guid.NewGuid(), Matching(), Now));
        Assert.Throws<PropertyStatusConflictException>(() => property.RecordCadastreCheck(property.SellerId, Matching(), Now));
    }

    [Fact]
    public void PowerOfAttorney_BeforeTheCheck_OrWhenTheOwnerIsTheSeller_IsRejected()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);

        Assert.Throws<BusinessRuleViolationException>(() => property.AttachPowerOfAttorney(BrokerId, DocumentFileType.Pdf, 2048, Now));

        property.RecordCadastreCheck(BrokerId, Matching(), Now);
        Assert.Throws<BusinessRuleViolationException>(() => property.AttachPowerOfAttorney(BrokerId, DocumentFileType.Pdf, 2048, Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(DocumentFileRules.MaxSizeBytes + 1)]
    public void PowerOfAttorney_WithAWrongSize_IsRejected(long size)
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);
        property.RecordCadastreCheck(BrokerId, NotMatching(), Now);

        Assert.Throws<BusinessRuleViolationException>(() => property.AttachPowerOfAttorney(BrokerId, DocumentFileType.Pdf, size, Now));
        Assert.False(property.IsCadastreVerified);
    }

    [Fact]
    public void ReplacingThePowerOfAttorney_ReturnsTheOldKey()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);
        property.RecordCadastreCheck(BrokerId, NotMatching(), Now);
        Assert.Null(property.AttachPowerOfAttorney(BrokerId, DocumentFileType.Pdf, 2048, Now));

        var previous = property.AttachPowerOfAttorney(BrokerId, DocumentFileType.Jpeg, 2048, Now);

        Assert.Equal($"{property.Id}/power-of-attorney.pdf", previous);
        Assert.Equal($"{property.Id}/power-of-attorney.jpg", property.PowerOfAttorneyKey);
    }

    [Fact]
    public void CorrectingToOwnerIsTheSeller_RemovesThePowerOfAttorney()
    {
        var property = PropertyFactory.InStatus(PropertyStatus.Represented);
        property.RecordCadastreCheck(BrokerId, NotMatching(), Now);
        property.AttachPowerOfAttorney(BrokerId, DocumentFileType.Pdf, 2048, Now);

        var removed = property.RecordCadastreCheck(BrokerId, Matching(), Now.AddHours(1));

        Assert.Equal($"{property.Id}/power-of-attorney.pdf", removed);
        Assert.Null(property.PowerOfAttorneyKey);
        Assert.Null(property.CadastreCheck!.PowerOfAttorneyNote);
        Assert.Equal(Now.AddHours(1), property.CadastreCheck.CheckedAt);
        Assert.True(property.IsCadastreVerified);
    }

    [Fact]
    public void NoCheck_IsNotVerified()
    {
        Assert.False(PropertyFactory.InStatus(PropertyStatus.Represented).IsCadastreVerified);
    }

    [Fact]
    public void DocumentType_IsReadFromTheFirstBytes()
    {
        Assert.Equal(DocumentFileType.Pdf, DocumentFileRules.DetectType(TestImages.Pdf()));
        Assert.Equal(DocumentFileType.Jpeg, DocumentFileRules.DetectType(TestImages.Jpeg()));
        Assert.Equal(DocumentFileType.Png, DocumentFileRules.DetectType(TestImages.Png()));
        Assert.Null(DocumentFileRules.DetectType(TestImages.Exe()));
        Assert.Null(DocumentFileRules.DetectType([]));
    }

    internal static CadastreCheckDetails Matching(string ownerName = "Petar Petrović") => new()
    {
        OwnerName = ownerName,
        Encumbrances = " Hipoteka Banka Intesa ",
        IsRegisteredInCadastre = true,
        Note = "List nepokretnosti 1234, KO Vračar.",
        OwnerMatchesSeller = true,
        PowerOfAttorneyNote = "ignored when the owner is the seller",
    };

    internal static CadastreCheckDetails NotMatching(string? powerOfAttorneyNote = "Vlasnik je otac prodavca; potrebno punomoćje overeno kod notara.") => new()
    {
        OwnerName = "Jovan Petrović",
        IsRegisteredInCadastre = true,
        OwnerMatchesSeller = false,
        PowerOfAttorneyNote = powerOfAttorneyNote,
    };
}
