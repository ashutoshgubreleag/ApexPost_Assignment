namespace ApexPost.Branch.Services;

/// <summary>What "scan to find" does with a scanned tracking number: open the shipment, or offer to create it.</summary>
public sealed class ShipmentFinder(IShipmentDataService data)
{
    public async Task OpenAsync(string trackingNumber)
    {
        try
        {
            await data.GetShipmentAsync(trackingNumber);
        }
        catch (ApiProblem problem) when (problem.Status == 404)
        {
            if (await Nav.ConfirmAsync("No such shipment", $"{trackingNumber} is not in ApexPost yet.", "Create shipment", "Not now"))
                await Nav.GoToAsync(Routes.ShipmentEdit, (Routes.TrackingNumber, trackingNumber), (Routes.Mode, Routes.NewMode));
            return;
        }
        catch (ApiProblem problem)
        {
            await Nav.AlertAsync("Could not look up the shipment", ApiErrorMapper.Describe(problem));
            return;
        }

        await Nav.GoToAsync(Routes.ShipmentDetails, (Routes.TrackingNumber, trackingNumber));
    }
}
