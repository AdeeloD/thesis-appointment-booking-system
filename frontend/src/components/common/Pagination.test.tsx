import { render, screen, fireEvent } from '@testing-library/react';
import Pagination from './Pagination';

describe('Pagination', () => {
  const mockOnPageChange = jest.fn();

  beforeEach(() => {
    mockOnPageChange.mockClear();
  });

  it('should render pagination info', () => {
    render(
      <Pagination
        currentPage={1}
        totalPages={5}
        totalCount={50}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    expect(screen.getByText(/Megjelenítve/)).toBeInTheDocument();
    expect(screen.getByText(/összesen/)).toBeInTheDocument();
    const paginationText = screen.getByText(/Megjelenítve/).textContent;
    expect(paginationText).toContain('1');
    expect(paginationText).toContain('10');
    expect(paginationText).toContain('50');
  });

  it('should disable previous button on first page', () => {
    render(
      <Pagination
        currentPage={1}
        totalPages={5}
        totalCount={50}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    const prevButtons = screen.getAllByRole('button').filter((btn) => btn.disabled);
    expect(prevButtons.length).toBeGreaterThan(0);
  });

  it('should disable next button on last page', () => {
    render(
      <Pagination
        currentPage={5}
        totalPages={5}
        totalCount={50}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    const disabledButtons = screen.getAllByRole('button').filter((btn) => btn.disabled);
    expect(disabledButtons.length).toBeGreaterThan(0);
  });

  it('should call onPageChange when clicking next', () => {
    render(
      <Pagination
        currentPage={2}
        totalPages={5}
        totalCount={50}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    const nextButtons = screen.getAllByText('Következő');
    fireEvent.click(nextButtons[0]);

    expect(mockOnPageChange).toHaveBeenCalledWith(3);
  });

  it('should call onPageChange when clicking previous', () => {
    render(
      <Pagination
        currentPage={3}
        totalPages={5}
        totalCount={50}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    const prevButtons = screen.getAllByText('Előző');
    fireEvent.click(prevButtons[0]);

    expect(mockOnPageChange).toHaveBeenCalledWith(2);
  });

  it('should call onPageChange when clicking page number', () => {
    render(
      <Pagination
        currentPage={1}
        totalPages={5}
        totalCount={50}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    const page3Button = screen.getAllByRole('button').find(
      (btn) => btn.textContent === '3' && !btn.disabled
    );

    if (page3Button) {
      fireEvent.click(page3Button);
      expect(mockOnPageChange).toHaveBeenCalledWith(3);
    }
  });

  it('should calculate correct item range', () => {
    render(
      <Pagination
        currentPage={2}
        totalPages={3}
        totalCount={25}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    const paginationText = screen.getByText(/Megjelenítve/).textContent;
    expect(paginationText).toContain('11');
    expect(paginationText).toContain('20');
  });

  it('should show correct range for last page with partial results', () => {
    render(
      <Pagination
        currentPage={3}
        totalPages={3}
        totalCount={25}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    const paginationText = screen.getByText(/Megjelenítve/).textContent;
    expect(paginationText).toContain('21');
    expect(paginationText).toContain('25');
  });

  it('should show ellipsis for large page counts', () => {
    render(
      <Pagination
        currentPage={5}
        totalPages={20}
        totalCount={200}
        pageSize={10}
        onPageChange={mockOnPageChange}
      />
    );

    const ellipsis = screen.getAllByText('...');
    expect(ellipsis.length).toBeGreaterThan(0);
  });
});
