import { config } from '../config';
import type { Order } from '../types/orders';

export async function createOrder(): Promise<Order> {
  const response = await fetch(`${config.apiBaseUrl}/orders`, {
    method: 'POST',
  });

  if (!response.ok) {
    throw new Error(`Could not create the order (${response.status}).`);
  }

  return response.json() as Promise<Order>;
}

export async function waitForOrder(
  orderId: string,
  afterVersion: number,
  signal: AbortSignal,
): Promise<Order | null> {
  const response = await fetch(
    `${config.apiBaseUrl}/orders/${encodeURIComponent(orderId)}/wait?afterVersion=${afterVersion}`,
    { signal },
  );

  if (response.status === 204) {
    return null;
  }

  if (!response.ok) {
    throw new Error(`Could not wait for ${orderId} (${response.status}).`);
  }

  return response.json() as Promise<Order>;
}
