// The visual for Mac and Linux: trip.html with the shaders of trip.cs put in, so there is one set of them.
export const tripPage = (html: string, cs: string): string => {
  const shaders = Object.fromEntries([...cs.matchAll(/const string (\w+) = @"([^"]*)";/g)].map(([, name, text]) => [name, text]))
  return html.replace("'SHADERS'", () => JSON.stringify(shaders).replaceAll('<', '\\u003c'))
}
