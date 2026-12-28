export function familyInitials(name: string) {
  const words = name.match(/[\p{L}\p{N}]+/gu) ?? [];
  const significant = words.length > 1 && /^famil(?:y|ia)$/i.test(words[0] ?? "") ? words.slice(1) : words;
  return significant.slice(0, 2).map(word => Array.from(word)[0]?.toLocaleUpperCase()).join("") || "?";
}

export function familyIconUrl(iconPng: string) {
  return `data:image/png;base64,${iconPng}`;
}
