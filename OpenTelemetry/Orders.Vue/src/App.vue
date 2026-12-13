<template>
  <v-app>
    <v-main>
      <div class="mx-auto flex max-w-4xl flex-col gap-6 p-6">
        <div class="flex flex-col gap-1">
          <div class="text-2xl font-semibold">Shuttle.Hopper OpenTelemetry sample</div>
          <div class="text-sm opacity-70">
            Each order is handled by the validation, payment and shipping servers in turn, after which the web-api
            receives a completion message. The whole flow is a single distributed trace.
          </div>
        </div>

        <v-form class="flex flex-col gap-4 sm:flex-row sm:items-start" @submit.prevent="submit">
          <v-text-field
            v-model="customerName"
            label="Customer name"
            density="comfortable"
            hide-details="auto"
            class="flex-1"
          />
          <v-text-field
            v-model.number="amount"
            label="Amount"
            type="number"
            min="0.01"
            step="0.01"
            density="comfortable"
            hide-details="auto"
            class="sm:max-w-40"
          />
          <v-btn
            type="submit"
            color="primary"
            size="large"
            :loading="submitting"
            :disabled="!canSubmit"
            :prepend-icon="mdiSend"
          >
            Submit order
          </v-btn>
        </v-form>

        <v-alert v-if="error" type="error" variant="tonal" closable @click:close="error = ''">
          {{ error }}
        </v-alert>

        <div v-if="orders.length === 0" class="py-8 text-center opacity-60">
          No orders have been submitted yet.
        </div>

        <div v-else class="flex flex-col gap-3">
          <v-card v-for="order in orders" :key="order.id" variant="tonal">
            <div class="flex flex-col gap-3 p-4 sm:flex-row sm:items-center">
              <div class="flex items-center gap-3 sm:w-40">
                <v-progress-circular
                  v-if="order.status === 'Processing'"
                  indeterminate
                  size="24"
                  width="3"
                  color="primary"
                />
                <v-icon v-else :icon="mdiCheckCircle" color="success" />
                <v-chip :color="order.status === 'Completed' ? 'success' : 'primary'" size="small" label>
                  {{ order.status }}
                </v-chip>
              </div>

              <div class="flex min-w-0 flex-1 flex-col">
                <div class="font-medium">{{ order.customerName }} &middot; {{ order.amount.toFixed(2) }}</div>
                <div class="truncate font-mono text-xs opacity-60">order {{ order.id }}</div>
                <div class="truncate font-mono text-xs opacity-60">trace {{ order.traceId }}</div>
              </div>

              <div class="flex flex-col items-start gap-1 sm:items-end">
                <div v-if="order.status === 'Completed'" class="text-sm">
                  {{ order.trackingNumber }} in {{ Math.round(order.durationMilliseconds ?? 0) }} ms
                </div>
                <v-btn
                  :href="traceUrl(order.traceId)"
                  target="_blank"
                  variant="text"
                  size="small"
                  color="secondary"
                  :append-icon="mdiOpenInNew"
                >
                  View trace
                </v-btn>
              </div>
            </div>
          </v-card>
        </div>
      </div>
    </v-main>
  </v-app>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref } from "vue";
import { mdiCheckCircle, mdiOpenInNew, mdiSend } from "@mdi/js";
import { getOrder, registerOrder, traceUrl, type Order } from "@/api";

const customerName = ref("Ada Lovelace");
const amount = ref<number>(125);
const submitting = ref(false);
const error = ref("");
const orders = ref<Order[]>([]);

const canSubmit = computed(() => customerName.value.trim().length > 0 && amount.value > 0);

const submit = async () => {
  if (!canSubmit.value) {
    return;
  }

  submitting.value = true;
  error.value = "";

  try {
    const order = await registerOrder({ customerName: customerName.value.trim(), amount: amount.value });

    orders.value.unshift(order);
  } catch (e) {
    error.value = `The order could not be submitted; is the web-api running? (${e instanceof Error ? e.message : e})`;
  } finally {
    submitting.value = false;
  }
};

// Polls the web-api for every order whose distributed processing has not yet completed.
const poll = async () => {
  const pending = orders.value.filter((order) => order.status === "Processing");

  await Promise.all(
    pending.map(async (order) => {
      try {
        const latest = await getOrder(order.id);
        const index = orders.value.findIndex((item) => item.id === latest.id);

        if (index > -1) {
          orders.value[index] = latest;
        }
      } catch {
        // the next poll will try again
      }
    }),
  );
};

let timer: ReturnType<typeof setInterval> | undefined;

onMounted(() => {
  timer = setInterval(poll, 1000);
});

onUnmounted(() => {
  clearInterval(timer);
});
</script>
