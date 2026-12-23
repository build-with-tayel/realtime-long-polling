import { StyleSheet, Text, View } from 'react-native';
import type { LongPollingStats } from '../hooks/useLongPolling';

type WaitStatsProps = {
  stats: LongPollingStats;
};

export function WaitStats({ stats }: WaitStatsProps) {
  return (
    <View accessibilityLabel="Long polling statistics" style={styles.container}>
      <Stat label="Waits sent" value={stats.waitsSent} />
      <Stat label="Timeouts" value={stats.timeouts} />
      <Stat label="Updates" value={stats.updates} />
    </View>
  );
}

function Stat({ label, value }: { label: string; value: number }) {
  return (
    <View style={styles.stat}>
      <Text style={styles.value}>{value}</Text>
      <Text style={styles.label}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    backgroundColor: '#eff6ff',
    borderColor: '#bfdbfe',
    borderRadius: 18,
    borderWidth: 1,
    flexDirection: 'row',
    justifyContent: 'space-around',
    marginTop: 24,
    paddingVertical: 18,
  },
  stat: {
    alignItems: 'center',
    flex: 1,
  },
  value: {
    color: '#1e3a8a',
    fontSize: 24,
    fontWeight: '800',
  },
  label: {
    color: '#475569',
    fontSize: 13,
    marginTop: 4,
  },
});
