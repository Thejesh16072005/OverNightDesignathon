import '@testing-library/jest-dom/vitest';
import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { Health, Persona } from './main';

describe('PersonaUX components', () => {
  it('renders an accessible persona summary', () => {
    render(<Persona emoji="♿" name="Alex" role="Keyboard user" traits="Low vision" />);
    expect(screen.getByRole('heading', { name: 'Alex' })).toBeInDocument();
    expect(screen.getByRole('button', { name: 'Configure' })).toBeEnabled();
  });

  it('renders a labeled health score', () => {
    render(<Health label="Journey success" value={68} />);
    expect(screen.getByText('Journey success')).toBeInTheDocument();
    expect(screen.getByText('68')).toBeInTheDocument();
  });
});
