using DomusMind.Modules.Operation.Domain;

namespace DomusMind.Modules.Operation;

/// <summary>Camera images require a separately reviewed transport and the manager's current opening consent.</summary>
internal static class HomeCameraAccess
{
    internal const string Operation = "camera-snapshot";
    internal const string Definition = "home-assistant-rest-camera-snapshot-v1";

    internal static bool HasConsent(HomeAssistantConnection home, Guid household) =>
        home.AssignedFamilyId == household && home.OpenedToFamily && home.OpenedFamilyId == household
        && (home.OpenedDisclosureRevision == HomeDisclosure.Revision ||
            home.OpenedDisclosureRevision == HomeDisclosure.LegacyRevision);

    internal static bool SnapshotEligible(HomeAssistantEntity entity) =>
        HomeAssistantReadTransport.IsCameraEntity(entity.EntityId) && entity.Present && entity.Classified && !entity.Restricted;

    internal static bool Reviewed(HomeAssistantOperation? operation) =>
        operation is { Authorized: true, ObservedDefinitionHash: Definition, ReviewedDefinitionHash: Definition };
}
