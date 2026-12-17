import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ProductOptionsEditor } from './product-options-editor';

describe('ProductOptionsEditor', () => {
  let component: ProductOptionsEditor;
  let fixture: ComponentFixture<ProductOptionsEditor>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductOptionsEditor],
    }).compileComponents();

    fixture = TestBed.createComponent(ProductOptionsEditor);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
