namespace DomusMind.Modules.Operation;

/// <summary>Stable refusal codes. They are the only text a refused caller learns; none carries node or family content.</summary>
internal static class OperationCodes
{
    public const string ApplicationNotFound = "application_not_found";
    public const string ApplicationChanged = "application_changed";
    public const string ApplicationForbidden = "application_forbidden";
    public const string PreparationNotFound = "preparation_not_found";
    public const string PreparationChanged = "preparation_changed";
    public const string PreparationForbidden = "preparation_forbidden";
    public const string ExecutionNotFound = "execution_not_found";
    public const string ExecutionLeaseConflict = "execution_lease_conflict";
    public const string NodeNotFound = "node_not_found";
    public const string NodeNameTaken = "node_name_taken";
    public const string NodeDisabled = "node_disabled";
    public const string NodeNotEnabled = "node_not_enabled";
    public const string EnrolmentTokenInvalid = "enrolment_token_invalid";
    public const string CertificateBoundToAnotherNode = "certificate_bound_to_another_node";
    public const string UnknownCapability = "unknown_capability";
    public const string NotAReading = "not_a_reading";
    public const string GrantNotFound = "grant_not_found";
    public const string GrantNotUsable = "grant_not_usable";
    public const string ReviewDoesNotMatchDefinition = "review_does_not_match_definition";
    public const string ArgumentNotAllowed = "argument_not_allowed";
    public const string ArgumentMissing = "argument_missing";
    public const string RequestNotFound = "request_not_found";
    public const string NotAnAction = "not_an_action";
    public const string CanOnlyObserve = "can_only_observe";
    public const string ConfirmationNotFound = "confirmation_not_found";
    public const string ConfirmationDoesNotMatch = "confirmation_does_not_match";
    public const string ConfirmationUsed = "confirmation_used";
    public const string ConfirmationNotLive = "confirmation_not_live";
    public const string IdempotencyKeyMismatch = "idempotency_key_mismatch";
    public const string HomeNotFound = "home_not_found";
    public const string HomeEntityNotFound = "home_entity_not_found";
    public const string HomeAreaSuggestionsUnavailable = "home_area_suggestions_unavailable";
    public const string HomeRevisionChanged = "home_revision_changed";
    public const string HomeEntityChangeInvalid = "home_entity_change_invalid";
    public const string HomeConfigurationMissing = "home_configuration_missing";
    public const string HomeConnectionAlreadyRegistered = "home_connection_already_registered";
    public const string HomeAlreadyAssigned = "home_already_assigned";
    public const string NotAManager = "not_a_manager";
    public const string RecipeNotFound = "recipe_not_found";
    public const string RecipePlanNeeded = "recipe_plan_needed";
    public const string RecipeNotApproved = "recipe_not_approved";
    public const string RecipeBusy = "recipe_busy";
    public const string RecipeScheduleInvalid = "recipe_schedule_invalid";
    public const string DisclosureNotAcknowledged = "disclosure_not_acknowledged";
}

/// <summary>A refusal by a use case. The endpoint turns it into a status code; the handler never decides HTTP.</summary>
internal sealed class OperationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

/// <summary>Result of a command that returns nothing.</summary>
internal sealed record Done
{
    public static Done Instance { get; } = new();
}
