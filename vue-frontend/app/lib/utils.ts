import type { UserDto } from "~/api-client";

export const makePageTitle = (title?: string) =>
  title ? `${title} | Invoiceez` : "Invoiceez";

export function getUserDisplayName(user: UserDto): string {
  if (user.firstName && user.lastName)
    return `${user.firstName} ${user.lastName}`;
  return user.email ?? "";
}

export function getUserInitials(user: UserDto): string {
  const displayName = getUserDisplayName(user);
  return displayName
    .split(" ")
    .map((n) => n[0])
    .join("")
    .toUpperCase();
}
