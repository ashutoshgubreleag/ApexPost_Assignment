using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>The one set of rules for putting a parcel in a bag, used by the scanner and by the bag page.</summary>
public sealed class BagPacker(IShipmentDataService data)
{
    public async Task<(bool Added, string Message)> AddAsync(DispatchBag bag, string trackingNumber)
    {
        // Checked before asking the server: neither needs it.
        if (bag.Contains(trackingNumber))
        {
            bag.DuplicatesRejected++;
            return (false, $"{trackingNumber} is already in the bag.");
        }

        if (bag.IsFull) return (false, $"The bag is full ({bag.Limit}). {trackingNumber} was not added.");

        try
        {
            var shipment = await data.GetShipmentAsync(trackingNumber);
            bag.StartedAt ??= DateTimeOffset.Now;
            bag.Items.Add(new BagItem(shipment.TrackingNumber, shipment.RecipientName, shipment.City, shipment.WeightKg));
            return (true, $"Added {trackingNumber}: {bag.Items.Count} of {bag.Limit}.");
        }
        catch (ApiProblem problem) when (problem.Status == 404)
        {
            return (false, $"{trackingNumber} is not in ApexPost. Not added.");
        }
        catch (ApiProblem problem)
        {
            return (false, ApiErrorMapper.Describe(problem));
        }
    }
}
