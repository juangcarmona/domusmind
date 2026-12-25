namespace DomusMind.Modules.Calendar;

internal interface ICalendarSubscriptionTokenGenerator
{
    (string Token, string Hash) Create();
    string Hash(string token);
}
