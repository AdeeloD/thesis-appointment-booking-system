import { render, screen } from '@testing-library/react';
import StatsCard from './StatsCard';
import { ChartBarIcon } from '@heroicons/react/24/outline';

describe('StatsCard', () => {
  it('should render stat name and value', () => {
    render(
      <StatsCard
        name="Total Bookings"
        value={42}
        icon={ChartBarIcon}
        color="bg-blue-500"
      />
    );

    expect(screen.getByText('Total Bookings')).toBeInTheDocument();
    expect(screen.getByText('42')).toBeInTheDocument();
  });

  it('should render string value', () => {
    render(
      <StatsCard
        name="Revenue"
        value="$1,234"
        icon={ChartBarIcon}
        color="bg-green-500"
      />
    );

    expect(screen.getByText('$1,234')).toBeInTheDocument();
  });

  it('should render trend information when provided', () => {
    render(
      <StatsCard
        name="Active Users"
        value={100}
        icon={ChartBarIcon}
        color="bg-red-500"
        trend={{ value: 12.5, label: 'from last month' }}
      />
    );

    expect(screen.getByText('+12.5%')).toBeInTheDocument();
    expect(screen.getByText('from last month')).toBeInTheDocument();
  });

  it('should render negative trend correctly', () => {
    render(
      <StatsCard
        name="Pending"
        value={5}
        icon={ChartBarIcon}
        color="bg-yellow-500"
        trend={{ value: -5, label: 'from yesterday' }}
      />
    );

    expect(screen.getByText('-5%')).toBeInTheDocument();
    expect(screen.getByText('from yesterday')).toBeInTheDocument();
  });

  it('should not render trend section when not provided', () => {
    render(
      <StatsCard
        name="Total"
        value={999}
        icon={ChartBarIcon}
        color="bg-gray-500"
      />
    );

    expect(screen.queryByText('%')).not.toBeInTheDocument();
  });

  it('should apply correct color class', () => {
    const { container } = render(
      <StatsCard
        name="Test"
        value={1}
        icon={ChartBarIcon}
        color="bg-purple-500"
      />
    );

    const coloredElement = container.querySelector('.bg-purple-500');
    expect(coloredElement).toBeInTheDocument();
  });
});
