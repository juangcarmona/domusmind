export function TelegramPdfCaptions({ botUsername }: { botUsername: string }) {
  const bot = `@${botUsername}`;
  return (
    <ul>
      <li><code>{bot} guarda para la familia: Menú enero</code></li>
      <li><code>{bot} guarda en privado: Contrato</code></li>
      <li><code>{bot} guarda y permite buscar para la familia: Menú enero</code></li>
    </ul>
  );
}
