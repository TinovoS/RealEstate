using Property.App.DTOs;
using Property.Core.Entities;
using Property.Core.Enums;
using Property.Core.Exceptions;
using Property.Core.Interfaces;
using Property.Core.Search;

namespace Property.App.Services;

/// <inheritdoc />
public sealed class PropertyQueryService(IPropertyRepository properties) : IPropertyQueryService
{
    private static readonly IReadOnlyCollection<PropertyStatus> OpenForBrokers = [PropertyStatus.OpenForBrokers];

    /// <inheritdoc />
    public Task<PagedResponse<PropertyCardResponse>> SearchPublicAsync(PropertySearchRequest request, CancellationToken cancellationToken) =>
        SearchAsync(request.ToCriteria(RealEstateProperty.PublicStatuses), cancellationToken);

    /// <inheritdoc />
    public Task<PagedResponse<PropertyCardResponse>> SearchOpenForBrokersAsync(
        PropertySearchRequest request, CancellationToken cancellationToken) =>
        SearchAsync(request.ToCriteria(OpenForBrokers), cancellationToken);

    /// <inheritdoc />
    public async Task<PublicPropertyResponse> GetAsync(Guid propertyId, Guid? userId, bool isBroker, CancellationToken cancellationToken)
    {
        var property = await properties.GetByIdAsync(propertyId, cancellationToken);

        // A property the user may not see answers exactly like one that does not exist.
        return property is not null && property.CanBeViewedBy(userId, isBroker)
            ? PublicPropertyResponse.From(property)
            : throw new PropertyNotFoundException(propertyId);
    }

    private async Task<PagedResponse<PropertyCardResponse>> SearchAsync(PropertySearchCriteria criteria, CancellationToken cancellationToken)
    {
        var errors = criteria.Validate();
        if (errors.Count > 0)
        {
            throw new BusinessRuleViolationException(errors);
        }

        var page = await properties.SearchAsync(criteria, cancellationToken);

        return new PagedResponse<PropertyCardResponse>
        {
            Items = page.Items.Select(PropertyCardResponse.From).ToList(),
            Page = criteria.Page,
            PageSize = PropertySearchCriteria.PageSize,
            TotalCount = page.TotalCount,
        };
    }
}
