<script setup lang="ts">
import { getUserDisplayName, getUserInitials } from "~/lib/utils";

const colorMode = useColorMode()

const auth = useAuth();
const user = auth.getCurrentUser();
const displayName = getUserDisplayName(user!);
const initials = getUserInitials(user!);

const navigationItems = [
    { label: "Businesses", to: "/businesses" },
    { label: "Customers", to: "/customers" },
    { label: "Invoices", to: "/invoices" },
];

const userMenuItems = computed(() => [
    [{
        label: `Logged in as ${displayName}`,
        disabled: true,
    }],
    [{
        label: "Account",
        icon: "i-lucide-user",
        onSelect: () => navigateTo('/account'),
    }],
    [{
        label: colorMode.value === "dark" ? "Light Mode" : "Dark Mode",
        icon: colorMode.value === "dark" ? "i-lucide-sun" : "i-lucide-moon",
        onSelect: onThemeChange,
    }],
    [{
        label: "Log out",
        icon: "i-lucide-log-out",
        onSelect: onLogout,
    }],
]);

async function onLogout() {
    await auth.logout();
    navigateTo('/auth/login');
}

function onThemeChange() {
    colorMode.preference = colorMode.value === 'dark' ? 'light' : 'dark';
}
</script>

<template>
    <div class="h-full flex flex-col">
        <header>
            <div class="container mx-auto">
                <div class="flex justify-between items-center p-2">
                    <div>
                        <NuxtLink to="/" class="flex items-center max-w-28">
                            <InvoiceezLogo />
                        </NuxtLink>
                    </div>
                    <div class="flex gap-2 items-center">
                        <UNavigationMenu :items="navigationItems" />
                        <UDropdownMenu :items="userMenuItems" :content="{ align: 'end' }">
                            <UButton color="neutral" variant="ghost" square :aria-label="`Account menu for ${displayName}`">
                                <UAvatar :text="initials" size="sm" />
                            </UButton>
                        </UDropdownMenu>
                    </div>
                </div>
            </div>
        </header>
        <main class="flex-grow-1 px-2 pb-16">
            <div class="h-full mt-10">
                <slot />
            </div>
        </main>
        <AppFooter />
    </div>
</template>
