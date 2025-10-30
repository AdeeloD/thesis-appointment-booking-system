import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import ServiceCard from './ServiceCard';
import { Service } from '@/lib/types';

global.confirm = jest.fn();

const mockService: Service = {
  id: 'service-1',
  serviceProviderId: 'provider-1',
  name: 'Test Service',
  description: 'Test Description',
  duration: 60,
  price: 10000,
  category: 'Test Category',
  isActive: true,
  createdAt: '2025-01-01T00:00:00Z',
  updatedAt: '2025-01-01T00:00:00Z',
};

describe('ServiceCard', () => {
  let mockOnEdit: jest.Mock;
  let mockOnDelete: jest.Mock;

  beforeEach(() => {
    mockOnEdit = jest.fn().mockResolvedValue(undefined);
    mockOnDelete = jest.fn().mockResolvedValue(undefined);
    (global.confirm as jest.Mock).mockClear();
  });

  it('should render service information', () => {
    render(
      <ServiceCard
        service={mockService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    expect(screen.getByText('Test Service')).toBeInTheDocument();
    expect(screen.getByText('Test Description')).toBeInTheDocument();
    expect(screen.getByText('60 perc')).toBeInTheDocument();
    expect(screen.getByText(/10.*000 Ft/)).toBeInTheDocument();
    expect(screen.getByText('Test Category')).toBeInTheDocument();
  });

  it('should show active status badge', () => {
    render(
      <ServiceCard
        service={mockService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    expect(screen.getByText('Aktív')).toBeInTheDocument();
  });

  it('should show inactive status badge when service is not active', () => {
    const inactiveService = { ...mockService, isActive: false };
    render(
      <ServiceCard
        service={inactiveService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    expect(screen.getByText('Inaktív')).toBeInTheDocument();
  });

  it('should enter edit mode when edit button is clicked', async () => {
    render(
      <ServiceCard
        service={mockService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    const editButton = screen.getByTitle('Szerkesztés');
    fireEvent.click(editButton);

    await waitFor(() => {
      expect(screen.getByDisplayValue('Test Service')).toBeInTheDocument();
      expect(screen.getByDisplayValue('Test Description')).toBeInTheDocument();
      expect(screen.getByDisplayValue('60')).toBeInTheDocument();
      expect(screen.getByDisplayValue('10000')).toBeInTheDocument();
    });
  });

  it('should update service when save button is clicked', async () => {
    render(
      <ServiceCard
        service={mockService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    fireEvent.click(screen.getByTitle('Szerkesztés'));

    const nameInput = screen.getByDisplayValue('Test Service');
    await userEvent.clear(nameInput);
    await userEvent.type(nameInput, 'Updated Service');

    fireEvent.click(screen.getByText('Mentés'));

    await waitFor(() => {
      expect(mockOnEdit).toHaveBeenCalledWith('service-1', {
        name: 'Updated Service',
        description: 'Test Description',
        duration: 60,
        price: 10000,
        category: 'Test Category',
      });
    });
  });

  it('should cancel edit mode and reset data', async () => {
    render(
      <ServiceCard
        service={mockService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    fireEvent.click(screen.getByTitle('Szerkesztés'));

    const nameInput = screen.getByDisplayValue('Test Service');
    await userEvent.clear(nameInput);
    await userEvent.type(nameInput, 'Changed Name');

    fireEvent.click(screen.getByText('Mégse'));

    await waitFor(() => {
      expect(screen.queryByDisplayValue('Changed Name')).not.toBeInTheDocument();
      expect(screen.getByText('Test Service')).toBeInTheDocument();
    });
  });

  it('should call onDelete when delete is confirmed', async () => {
    (global.confirm as jest.Mock).mockReturnValue(true);

    render(
      <ServiceCard
        service={mockService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    const deleteButton = screen.getByTitle('Törlés');
    fireEvent.click(deleteButton);

    await waitFor(() => {
      expect(global.confirm).toHaveBeenCalledWith(
        'Biztosan törölni szeretné ezt a szolgáltatást?'
      );
      expect(mockOnDelete).toHaveBeenCalledWith('service-1');
    });
  });

  it('should not call onDelete when delete is cancelled', () => {
    (global.confirm as jest.Mock).mockReturnValue(false);

    render(
      <ServiceCard
        service={mockService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    const deleteButton = screen.getByTitle('Törlés');
    fireEvent.click(deleteButton);

    expect(mockOnDelete).not.toHaveBeenCalled();
  });

  it('should format price with Hungarian locale', () => {
    const expensiveService = { ...mockService, price: 1234567 };
    render(
      <ServiceCard
        service={expensiveService}
        onEdit={mockOnEdit}
        onDelete={mockOnDelete}
      />
    );

    expect(screen.getByText(/1.*234.*567 Ft/)).toBeInTheDocument();
  });
});
