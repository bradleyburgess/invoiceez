<script setup>
useHead({
    title: "Invoiceez",
    htmlAttrs: {
        lang: "en",
        class: 'h-screen min-h-screen',
    },
    bodyAttrs: {
        class: "h-screen min-h-screen",
    },
    link: [{ rel: "icon", type: "image/svg+xml", href: "/favicon.svg" }],
    meta: [
        { name: 'description', value: 'Invoiceez - simple invoicing made simple' },
    ]
});

useSeoMeta({
    title: 'Invoiceez',
    ogTitle: 'Invoiceez',
    description: 'Simple invoicing made simple',
    ogDescription: 'Simple invoicing made simple',
    twitterCard: 'summary_large_image',
})
</script>

<template>
    <UApp>
        <NuxtRouteAnnouncer />
        <NuxtLayout>
            <NuxtPage />
        </NuxtLayout>
    </UApp>
</template>
