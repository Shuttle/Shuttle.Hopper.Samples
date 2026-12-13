import axios from "axios";

export interface Order {
  amount: number;
  completedAt?: string;
  customerName: string;
  durationMilliseconds?: number;
  id: string;
  registeredAt: string;
  status: "Processing" | "Completed";
  traceId: string;
  trackingNumber: string;
}

export interface RegisterOrder {
  amount: number;
  customerName: string;
}

const api = axios.create({
  baseURL: import.meta.env.VITE_ORDERS_API_URL,
});

export const registerOrder = async (model: RegisterOrder): Promise<Order> =>
  (await api.post<Order>("v1/orders", model)).data;

export const getOrder = async (id: string): Promise<Order> =>
  (await api.get<Order>(`v1/orders/${id}`)).data;

/**
 * Builds a Grafana Explore URL that opens the given trace in the Tempo data source of the LGTM stack.
 */
export const traceUrl = (traceId: string): string => {
  const panes = {
    a: {
      datasource: "tempo",
      queries: [
        {
          refId: "A",
          datasource: { type: "tempo", uid: "tempo" },
          queryType: "traceql",
          query: traceId,
        },
      ],
      range: { from: "now-1h", to: "now" },
    },
  };

  return `${import.meta.env.VITE_GRAFANA_URL}/explore?schemaVersion=1&orgId=1&panes=${encodeURIComponent(JSON.stringify(panes))}`;
};
