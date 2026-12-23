import { useEffect, useRef, useState } from 'react';
import { waitForOrder } from '../services/orders';
import type { Order } from '../types/orders';

export type LongPollingStats = {
  waitsSent: number;
  timeouts: number;
  updates: number;
};

const initialStats: LongPollingStats = {
  waitsSent: 0,
  timeouts: 0,
  updates: 0,
};

export function useLongPolling(
  orders: Order[],
  onOrderUpdated: (order: Order) => void,
) {
  const [stats, setStats] = useState(initialStats);
  const [waitError, setWaitError] = useState<string | null>(null);
  const controllers = useRef(new Map<string, AbortController>());
  const updateOrder = useRef(onOrderUpdated);

  useEffect(() => {
    updateOrder.current = onOrderUpdated;
  }, [onOrderUpdated]);

  useEffect(() => {
    const activeOrderIds = new Set(
      orders
        .filter((order) => order.status !== 'Delivered')
        .map((order) => order.id),
    );

    for (const [orderId, controller] of controllers.current) {
      if (!activeOrderIds.has(orderId)) {
        controller.abort();
        controllers.current.delete(orderId);
      }
    }

    for (const order of orders) {
      if (order.status === 'Delivered' || controllers.current.has(order.id)) {
        continue;
      }

      const controller = new AbortController();
      controllers.current.set(order.id, controller);
      void runWaitLoop(order, controller);
    }

    async function runWaitLoop(order: Order, controller: AbortController) {
      let version = order.version;

      try {
        while (!controller.signal.aborted) {
          setStats((current) => ({
            ...current,
            waitsSent: current.waitsSent + 1,
          }));

          const updated = await waitForOrder(
            order.id,
            version,
            controller.signal,
          );

          if (updated === null) {
            setStats((current) => ({
              ...current,
              timeouts: current.timeouts + 1,
            }));
            continue;
          }

          version = updated.version;
          setWaitError(null);
          setStats((current) => ({
            ...current,
            updates: current.updates + 1,
          }));
          updateOrder.current(updated);

          if (updated.status === 'Delivered') {
            break;
          }
        }
      } catch (error) {
        if (!controller.signal.aborted) {
          setWaitError(
            error instanceof Error
              ? error.message
              : `The wait for ${order.id} failed.`,
          );
        }
      } finally {
        if (controllers.current.get(order.id) === controller) {
          controllers.current.delete(order.id);
        }
      }
    }
  }, [orders]);

  useEffect(
    () => () => {
      for (const controller of controllers.current.values()) {
        controller.abort();
      }
      controllers.current.clear();
    },
    [],
  );

  return { stats, waitError };
}
