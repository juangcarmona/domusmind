using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Agents;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Requests;

/// <summary>Shows the child's current disclosure before accepting a durable chat turn.</summary>
internal static class ChildChatDisclosure
{
    internal static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapGet("/disclosure", async (HttpContext http, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await dispatcher.Dispatch(new Query(), ct)).ToHttp(Results.Ok);
            })
            .Produces<Disclosure>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

    internal static Disclosure For(string? language)
    {
        var text = language?.Split('-', '_')[0].ToLowerInvariant() switch
        {
            "es" => "Las personas responsables de tu hogar pueden leer lo que escribes aquí y las respuestas. Solo tú puedes escribir en esta conversación. Tus mensajes no se publican en el grupo familiar.",
            "de" => "Die Erwachsenen, die deinen Haushalt verwalten, können hier deine Nachrichten und die Antworten lesen. Nur du kannst hier schreiben. Deine Nachrichten erscheinen nicht in der Familiengruppe.",
            "fr" => "Les responsables de ton foyer peuvent lire tes messages et les réponses ici. Toi seul peux écrire dans cette conversation. Tes messages ne sont pas publiés dans le groupe familial.",
            "it" => "Chi gestisce la tua famiglia può leggere i tuoi messaggi e le risposte qui. Solo tu puoi scrivere in questa conversazione. I tuoi messaggi non vengono pubblicati nel gruppo di famiglia.",
            "ja" => "家の管理者は、ここであなたが書いたことや返事を読むことができます。この会話に書けるのはあなただけです。メッセージは家族のグループには公開されません。",
            "zh" => "家庭管理员可以看到你在这里发的消息和收到的回复。只有你可以在这个对话中发消息。你的消息不会发布到家庭群里。",
            _ => "The people who manage your household can read your messages and the replies here. Only you can write in this conversation. Your messages are not posted to the family group.",
        };
        return new Disclosure(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))), text);
    }

    internal sealed record Query : IQuery<CallResult<Disclosure>>;
    internal sealed record Disclosure(string Revision, string Text);

    internal sealed class Handler(ICurrentUser user, IUserFamilyAccessReader households, IHouseholdReader members)
        : IQueryHandler<Query, CallResult<Disclosure>>
    {
        public async Task<CallResult<Disclosure>> Handle(Query query, CancellationToken ct)
        {
            if (user.UserId is not { } account) return CallResult<Disclosure>.Failed(CallStatus.Unauthorized);
            if (await households.GetFamilyIdForUserAsync(account, ct) is not { } family
                || await members.FindMemberByAccountAsync(family, account, ct) is not { Role: "Child" })
                return CallResult<Disclosure>.Failed(CallStatus.NotFound);

            return CallResult<Disclosure>.Ok(For((await members.GetSettingsAsync(family, ct))?.PrimaryLanguageCode));
        }
    }
}
