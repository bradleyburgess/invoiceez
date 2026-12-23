import type { UserDto } from "~/api-client";
import type { FormFieldError } from "~/lib/types";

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

export function mapFormErrors(
  formErrors: Record<string, string[]> | null | undefined
): FormFieldError[] {
  return Object.entries(formErrors ?? {}).map(([name, messages]) => ({
    name,
    message: messages.join(", "),
  }));
}
