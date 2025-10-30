import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import BookingActions from './BookingActions';
import { Booking, BookingStatus } from '@/lib/types';

const createMockBooking = (status: BookingStatus): Booking => ({
  id: 'booking-1',
  serviceId: 'service-1',
  serviceName: 'Test Service',
  serviceProviderId: 'provider-1',
  serviceProviderName: 'Test Provider',
  customerName: 'John Doe',
  customerEmail: 'john@example.com',
  customerPhone: '+36301234567',
  appointmentDate: '2025-12-25',
  startTime: '10:00',
  endTime: '11:00',
  status: status,
  bookedPrice: 10000,
  notes: '',
  createdAt: '2025-01-01T00:00:00Z',
  updatedAt: '2025-01-01T00:00:00Z',
});

describe('BookingActions', () => {
  let mockOnCancel: jest.Mock;
  let mockOnReschedule: jest.Mock;

  beforeEach(() => {
    mockOnCancel = jest.fn();
    mockOnReschedule = jest.fn();
  });

  describe('Pending booking', () => {
    it('should show both cancel and reschedule buttons', () => {
      const booking = createMockBooking(BookingStatus.PENDING);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      expect(screen.getByText('Időpont módosítása')).toBeInTheDocument();
      expect(screen.getByText('Foglalás lemondása')).toBeInTheDocument();
    });

    it('should call onReschedule when reschedule button is clicked', () => {
      const booking = createMockBooking(BookingStatus.PENDING);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      fireEvent.click(screen.getByText('Időpont módosítása'));
      expect(mockOnReschedule).toHaveBeenCalled();
    });
  });

  describe('Confirmed booking', () => {
    it('should show both cancel and reschedule buttons', () => {
      const booking = createMockBooking(BookingStatus.CONFIRMED);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      expect(screen.getByText('Időpont módosítása')).toBeInTheDocument();
      expect(screen.getByText('Foglalás lemondása')).toBeInTheDocument();
    });
  });

  describe('Cancelled booking', () => {
    it('should not show any action buttons', () => {
      const booking = createMockBooking(BookingStatus.CANCELLED);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      expect(screen.queryByText('Időpont módosítása')).not.toBeInTheDocument();
      expect(screen.queryByText('Foglalás lemondása')).not.toBeInTheDocument();
    });
  });

  describe('Completed booking', () => {
    it('should not show any action buttons', () => {
      const booking = createMockBooking(BookingStatus.COMPLETED);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      expect(screen.queryByText('Időpont módosítása')).not.toBeInTheDocument();
      expect(screen.queryByText('Foglalás lemondása')).not.toBeInTheDocument();
    });
  });

  describe('Cancel modal', () => {
    it('should open cancel modal when cancel button is clicked', async () => {
      const booking = createMockBooking(BookingStatus.PENDING);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      fireEvent.click(screen.getByText('Foglalás lemondása'));

      await waitFor(() => {
        expect(screen.getByText('Lemondás oka (opcionális)')).toBeInTheDocument();
        expect(
          screen.getByText(/Biztos.*mondani ezt a foglalást/)
        ).toBeInTheDocument();
      });
    });

    it('should close modal when clicking Mégsem', async () => {
      const booking = createMockBooking(BookingStatus.PENDING);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      fireEvent.click(screen.getByText('Foglalás lemondása'));

      await waitFor(() => {
        const cancelButton = screen.getByText('Mégsem');
        fireEvent.click(cancelButton);
      });

      await waitFor(() => {
        expect(screen.queryByText('Lemondás oka (opcionális)')).not.toBeInTheDocument();
      });
    });

    it('should call onCancel with reason when confirmed', async () => {
      const booking = createMockBooking(BookingStatus.PENDING);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      fireEvent.click(screen.getByText('Foglalás lemondása'));

      const textarea = screen.getByPlaceholderText(/Váratlan program miatt/);
      await userEvent.type(textarea, 'Unable to attend');

      const confirmButton = screen.getByText('Lemondás megerősítése');
      fireEvent.click(confirmButton);

      await waitFor(() => {
        expect(mockOnCancel).toHaveBeenCalledWith('Unable to attend');
      });
    });

    it('should call onCancel without reason when confirmed with empty reason', async () => {
      const booking = createMockBooking(BookingStatus.PENDING);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      fireEvent.click(screen.getByText('Foglalás lemondása'));

      await waitFor(() => {
        const confirmButton = screen.getByText('Lemondás megerősítése');
        fireEvent.click(confirmButton);
      });

      await waitFor(() => {
        expect(mockOnCancel).toHaveBeenCalledWith('');
      });
    });

    it('should reset reason when modal is closed and reopened', async () => {
      const booking = createMockBooking(BookingStatus.PENDING);
      render(
        <BookingActions
          booking={booking}
          onCancel={mockOnCancel}
          onReschedule={mockOnReschedule}
        />
      );

      fireEvent.click(screen.getByText('Foglalás lemondása'));

      const textarea = screen.getByPlaceholderText(/Váratlan program miatt/);
      await userEvent.type(textarea, 'Some reason');

      const cancelButton = screen.getByText('Mégsem');
      fireEvent.click(cancelButton);

      await waitFor(() => {
        fireEvent.click(screen.getByText('Foglalás lemondása'));
      });

      await waitFor(() => {
        const newTextarea = screen.getByPlaceholderText(/Váratlan program miatt/);
        expect(newTextarea).toHaveValue('');
      });
    });
  });
});
