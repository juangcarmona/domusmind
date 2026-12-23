using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Application.Tests.Chats;

public sealed class TelegramAgendaQuestionTests
{
    // Wednesday 23 December 2026, 11:00 in Madrid.
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-23T10:00:00Z");
    private static readonly Guid Juan = Guid.NewGuid(), Vera = Guid.NewGuid(), Gema = Guid.NewGuid();
    private static readonly TelegramAgendaMember[] Members =
        [new(Juan, "Juan García", null), new(Gema, "Gema López", null), new(Vera, "Verónica", "Vera")];

    private static TelegramQuestion Ask(string text, DateTimeOffset? now = null) =>
        TelegramQuestion.Parse("@fixture_bot " + text, TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"), now ?? Now);

    [Theory]
    [InlineData("¿Qué toca hoy?", "2026-12-23", "2026-12-23")]
    [InlineData("¿Qué hay en la agenda?", "2026-12-23", "2026-12-23")]
    [InlineData("¿Qué hay en la agenda el jueves?", "2026-12-24", "2026-12-24")]
    [InlineData("qué toca el jueves", "2026-12-24", "2026-12-24")]
    [InlineData("¿Qué toca el miércoles?", "2026-12-23", "2026-12-23")]
    [InlineData("¿Qué toca el miércoles que viene?", "2026-12-30", "2026-12-30")]
    [InlineData("¿Qué hay hoy por la mañana?", "2026-12-23", "2026-12-23")]
    [InlineData("¿Qué hay esta mañana?", "2026-12-23", "2026-12-23")]
    [InlineData("¿Qué hay mañana por la mañana?", "2026-12-24", "2026-12-24")]
    [InlineData("agenda de mañana", "2026-12-24", "2026-12-24")]
    [InlineData("¿Qué hay pasado mañana?", "2026-12-25", "2026-12-25")]
    [InlineData("¿Qué hubo ayer?", "2026-12-22", "2026-12-22")]
    [InlineData("¿Qué toca el 14 de enero?", "2027-01-14", "2027-01-14")]
    [InlineData("¿Qué toca el jueves 14 de enero?", "2027-01-14", "2027-01-14")]
    [InlineData("¿Qué toca el 14/1?", "2027-01-14", "2027-01-14")]
    [InlineData("¿Qué toca el 14 de enero de 2028?", "2028-01-14", "2028-01-14")]
    [InlineData("¿Qué toca el día 14?", "2027-01-14", "2027-01-14")]
    [InlineData("¿Qué toca el 29 de febrero?", "2028-02-29", "2028-02-29")]
    [InlineData("¿Qué hay hoy y mañana?", "2026-12-23", "2026-12-24")]
    [InlineData("¿Qué hay el fin de semana?", "2026-12-26", "2026-12-27")]
    [InlineData("¿Qué hay esta semana?", "2026-12-23", "2026-12-29")]
    [InlineData("¿Qué hay la semana que viene?", "2026-12-28", "2027-01-03")]
    [InlineData("¿Qué hay el lunes de la semana que viene?", "2026-12-28", "2026-12-28")]
    [InlineData("¿Qué hay del viernes al lunes?", "2026-12-25", "2026-12-28")]
    [InlineData("¿Qué hay del 4 al 8 de enero?", "2027-01-04", "2027-01-08")]
    [InlineData("¿Qué tengo el 14?", "2027-01-14", "2027-01-14")]
    [InlineData("¿Qué toca el jueves 14?", "2027-01-14", "2027-01-14")]
    [InlineData("¿Qué toca el día 14 de enero?", "2027-01-14", "2027-01-14")]
    [InlineData("¿Qué hubo el lunes pasado?", "2026-12-21", "2026-12-21")]
    [InlineData("¿Qué hubo la semana pasada?", "2026-12-14", "2026-12-20")]
    [InlineData("¿Qué hubo el fin de semana pasado?", "2026-12-19", "2026-12-20")]
    [InlineData("¿Qué hay en la agenda dentro de dos semanas?", "2027-01-06", "2027-01-06")]
    [InlineData("¿Qué hay dentro de 3 días?", "2026-12-26", "2026-12-26")]
    [InlineData("¿Qué hay en la agenda en enero?", "2027-01-01", "2027-01-31")]
    [InlineData("¿Qué hay este mes?", "2026-12-23", "2026-12-31")]
    [InlineData("¿Qué hay en la agenda de esta semana?", "2026-12-23", "2026-12-29")]
    [InlineData("¿Qué hay esta noche?", "2026-12-23", "2026-12-23")]
    [InlineData("¿Puedes decirme qué hay el jueves?", "2026-12-24", "2026-12-24")]
    [InlineData("¿Qué hay los próximos 3 días?", "2026-12-23", "2026-12-25")]
    public void Days_are_read_as_people_say_them(string text, string from, string to)
    {
        var question = Ask(text);
        Assert.Equal("Agenda", question.Capability); Assert.Null(question.Clarification); Assert.False(question.IsAction);
        Assert.Equal((DateOnly.Parse(from), DateOnly.Parse(to)), (question.From, question.To));
    }

    [Theory]
    [InlineData("¿Qué toca el 31 de febrero?")]
    [InlineData("¿Qué toca el 14/13?")]
    [InlineData("¿Qué hay en la agenda dentro de un mes?")]
    [InlineData("¿Qué hay en la agenda el 45?")]
    [InlineData("¿Qué hay el lunes y el viernes?")]
    [InlineData("agenda 32 días")]
    public void A_day_that_cannot_be_understood_is_asked_about(string text) => Assert.NotNull(Ask(text).Clarification);

    [Theory]
    [InlineData("el jueves tengo que ir al dentista")]
    [InlineData("tengo dentista el jueves que viene")]
    [InlineData("dentista de Vera el 14 de enero")]
    [InlineData("Cenamos con los abuelos esta noche a las 21:00")]
    [InlineData("¿Puedes meter una cena el jueves a las 21:00?")]
    public void Telling_about_a_day_is_not_a_question_about_the_agenda(string text) => Assert.Null(Ask(text).Capability);

    [Theory]
    [InlineData("¿Qué hay en la lista de la compra del mes?", "Lists")]
    [InlineData("¿Qué tareas hay el jueves?", "Tasks")]
    [InlineData("¿Qué tareas hay este mes?", "Tasks")]
    public void Other_questions_keep_their_own_area(string text, string capability)
    {
        Assert.Equal(capability, Ask(text).Capability); Assert.Null(Ask(text).Clarification);
    }

    [Theory]
    [InlineData("2026-10-24T22:30:00Z", "2026-10-26")] // 00:30 on the 25th, when the clock goes back
    [InlineData("2026-03-28T23:30:00Z", "2026-03-30")] // 00:30 on the 29th, when it goes forward
    [InlineData("2026-12-31T22:30:00Z", "2027-01-01")] // 23:30 on New Year's Eve
    public void Tomorrow_follows_the_household_clock(string now, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), Ask("¿Qué hay mañana?", DateTimeOffset.Parse(now)).From);

    [Fact]
    public void A_question_can_be_about_oneself_or_other_members()
    {
        Assert.Equal([Juan], People("¿Qué tengo hoy?"));
        Assert.Equal([Vera], People("¿Qué tiene Vera el jueves?"));
        Assert.Equal([Vera], People("¿Qué tiene hoy verónica?"));
        Assert.Equal(new[] { Gema, Vera }.Order(), People("¿Qué tienen Vera y Gema mañana?").Order());
        Assert.Equal([Gema], People("agenda de Gema para el 14 de enero"));
        Assert.Empty(People("¿Qué toca hoy?"));
        Assert.Empty(People("¿Qué tenemos hoy?"));
        Assert.Empty(People("agenda de la familia para hoy"));
        Assert.Empty(People("¿Qué hay en la agenda de esta semana?"));
        Assert.Empty(People("planes para este fin de semana"));
        Assert.Empty(People("¿Qué hace falta para mañana?"));
        Assert.Equal([Juan], People("¿Qué planes tengo hoy?"));
        Assert.Equal([Juan], People("¿Qué reuniones tengo mañana?"));
        Assert.True(Ask("¿Qué toca hoy, por persona?").ByMember);
        Assert.True(Ask("¿Quién está libre el sábado?").ByMember);

        static IReadOnlyList<Guid> People(string text)
        {
            var (people, problem) = Ask(text).Subject!.Resolve(Members, Juan);
            Assert.Null(problem); return people;
        }
    }

    [Fact]
    public void An_unknown_or_repeated_name_is_asked_about_instead_of_answering_for_everyone()
    {
        Assert.Contains("lucas", Ask("¿Qué tiene Lucas hoy?").Subject!.Resolve(Members, Juan).Problem);
        TelegramAgendaMember[] twoVeras = [.. Members, new(Guid.NewGuid(), "Vera Ruiz", null)];
        Assert.Contains("nombre completo", Ask("¿Qué tiene Vera hoy?").Subject!.Resolve(twoVeras, Juan).Problem);
        var (people, problem) = Ask("¿Qué tiene Vera Ruiz hoy?").Subject!.Resolve(twoVeras, Juan);
        Assert.Null(problem); Assert.Equal([twoVeras[^1].Id], people);
    }

    [Fact]
    public void A_name_that_is_also_a_word_does_not_change_an_ordinary_question()
    {
        TelegramAgendaMember[] members = [new(Vera, "Luz", null)];
        Assert.Empty(Ask("¿Quién paga la luz hoy?").Subject!.Resolve(members, Juan).People);
        Assert.Equal([Vera], Ask("¿Qué tiene Luz hoy?").Subject!.Resolve(members, Juan).People);
    }
}
